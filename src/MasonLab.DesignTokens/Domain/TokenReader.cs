using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json;
using MasonLab.DesignTokens.SharedKernel;

namespace MasonLab.DesignTokens.Domain;

/// <summary>Merges, expands <c>$extends</c>, walks and resolves DTCG documents.</summary>
internal sealed class TokenReader
{
    private static readonly JsonDocumentOptions Lenient = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    private readonly JsonObject _root;
    private readonly Dictionary<string, RawToken> _raw = new(StringComparer.Ordinal);
    private readonly List<string> _order = [];
    private readonly Dictionary<string, DesignToken> _resolved = new(StringComparer.Ordinal);
    private readonly List<string> _resolving = [];

    private TokenReader(JsonObject root) => _root = root;

    public static IReadOnlyList<DesignToken> Read(IReadOnlyList<(string Json, string Name)> documents)
    {
        var root = new JsonObject();
        foreach (var (json, name) in documents)
        {
            JsonNode? node;
            try
            {
                node = JsonNode.Parse(json, documentOptions: Lenient);
            }
            catch (JsonException ex)
            {
                throw new DesignTokenException($"{name} is not valid JSON: {ex.Message}", ex);
            }

            Merge(root, node as JsonObject ?? throw new DesignTokenException($"{name} must be a JSON object."));
        }

        var reader = new TokenReader(root);
        reader.Expand(root, string.Empty, []);
        reader.Walk(root, [], null, null);
        return [.. reader._order.Select(reader.Resolve)];
    }

    // Later documents and $extends overrides win path by path; a token replaces whatever was at its path.
    private static void Merge(JsonObject target, JsonObject source)
    {
        foreach (var (name, value) in source.ToList())
        {
            if (value is JsonObject group && !group.ContainsKey("$value")
                && target[name] is JsonObject existing && !existing.ContainsKey("$value"))
            {
                Merge(existing, group);
            }
            else
            {
                target[name] = value?.DeepClone();
            }
        }
    }

    private void Expand(JsonObject group, string path, HashSet<string> stack)
    {
        if (group["$extends"] is JsonNode extends)
        {
            var reference = Alias(extends) ?? throw new DesignTokenException($"'{path}.$extends' must name a group as {{group.path}}.");
            if (!stack.Add(path))
            {
                throw new DesignTokenException($"'{path}' extends itself through {string.Join(" -> ", stack)}.");
            }
            if (Find(reference) is not JsonObject target || target.ContainsKey("$value"))
            {
                throw new DesignTokenException($"'{path}' extends '{reference}', which is not a group.");
            }

            Expand(target, reference, stack);
            var merged = (JsonObject)target.DeepClone();
            group.Remove("$extends");
            Merge(merged, group);
            group.Clear();
            foreach (var (name, value) in merged.ToList())
            {
                merged.Remove(name);
                group[name] = value;
            }
            stack.Remove(path);
        }

        foreach (var (name, value) in group.ToList())
        {
            if (!name.StartsWith('$') && value is JsonObject child && !child.ContainsKey("$value"))
            {
                Expand(child, path.Length == 0 ? name : $"{path}.{name}", stack);
            }
        }
    }

    private JsonNode? Find(string path)
    {
        JsonNode? node = _root;
        foreach (var segment in path.Split('.'))
        {
            node = node is JsonObject obj && obj.TryGetPropertyValue(segment, out var next) ? next : null;
        }

        return node;
    }

    private void Walk(JsonObject group, List<string> segments, string? groupType, string? groupDeprecated)
    {
        foreach (var (name, value) in group)
        {
            var path = string.Join('.', segments.Append(name));
            if (name.StartsWith('$') && name != "$root")
            {
                continue;
            }
            if (name.IndexOfAny(['{', '}', '.']) >= 0)
            {
                throw new DesignTokenException($"'{path}': a name cannot contain '{{', '}}' or '.'.");
            }
            if (value is not JsonObject obj)
            {
                throw new DesignTokenException($"'{path}' is neither a token (an object with $value) nor a group.");
            }

            var deprecated = Deprecation(obj["$deprecated"], path) ?? groupDeprecated;
            if (!obj.ContainsKey("$value"))
            {
                if (name == "$root")
                {
                    throw new DesignTokenException($"'{path}' must be a token (no $value).");
                }

                Walk(obj, [.. segments, name], Text(obj["$type"]) ?? groupType, deprecated);
                continue;
            }

            var isRoot = name == "$root";
            List<string> names = isRoot ? [.. segments] : [.. segments, name];
            if (names.Count == 0)
            {
                throw new DesignTokenException("A $root token needs an enclosing group.");
            }

            var extensions = obj["$extensions"] as JsonObject;
            Add(new RawToken(path, names, obj["$value"], Text(obj["$type"]), groupType, Text(obj["$description"]), deprecated, isRoot, extensions));
            if (extensions?[TokenSet.ExtensionKey] is JsonObject settings && settings["ramp"] is JsonValue ramp
                && ramp.TryGetValue<bool>(out var wanted) && wanted)
            {
                foreach (var step in ColorRamp.Steps)
                {
                    var stepName = string.Create(CultureInfo.InvariantCulture, $"{names[^1]}-{step}");
                    var description = string.Create(CultureInfo.InvariantCulture, $"Step {step} of the {path} ramp.");
                    Add(new RawToken($"{path}.{step}", [.. names.Take(names.Count - 1), stepName], null, TokenTypes.Color, null, description, deprecated, false, null)
                    {
                        DerivedFrom = path,
                        Step = step,
                    });
                }
            }
        }
    }

    private void Add(RawToken token)
    {
        if (!_raw.TryAdd(token.Path, token))
        {
            throw new DesignTokenException($"'{token.Path}' is defined twice.");
        }

        _order.Add(token.Path);
    }

    private DesignToken Resolve(string path)
    {
        if (_resolved.TryGetValue(path, out var done))
        {
            return done;
        }
        if (_resolving.Contains(path))
        {
            throw new DesignTokenException($"Alias loop: {string.Join(" -> ", _resolving.Append(path))}.");
        }
        if (!_raw.TryGetValue(path, out var raw))
        {
            var from = _resolving.Count > 0 ? $"'{_resolving[^1]}' refers to '{path}'" : $"'{path}'";
            throw new DesignTokenException($"{from}, which is not a token.");
        }

        _resolving.Add(path);
        var token = raw.DerivedFrom is null ? ResolveWritten(raw) : ResolveStep(raw);
        _resolving.RemoveAt(_resolving.Count - 1);
        _resolved[path] = token;
        return token;
    }

    private DesignToken ResolveStep(RawToken raw)
    {
        var source = Resolve(raw.DerivedFrom!);
        if (source.Type != TokenTypes.Color || !source.GetColor().IsOpaque)
        {
            throw new DesignTokenException($"'{source.Path}': a ramp needs an opaque color token.");
        }

        var shade = ColorRamp.Generate(source.GetColor()).Single(s => s.Step == raw.Step);
        return Build(raw, TokenTypes.Color, JsonValue.Create(shade.Color.ToHex()), null);
    }

    private DesignToken ResolveWritten(RawToken raw)
    {
        string? aliasOf = null;
        string? type;
        JsonNode? value;
        if (Alias(raw.Value) is { } target)
        {
            var aliased = Resolve(target);
            type = raw.Type ?? aliased.Type;
            value = JsonNode.Parse(aliased.Value.GetRawText());
            aliasOf = aliased.Path;
            if (type != aliased.Type)
            {
                throw new DesignTokenException($"'{raw.Path}' is a {type} token but aliases the {aliased.Type} token '{aliased.Path}'.");
            }
        }
        else if (Pointer(raw.Value) is { } pointer)
        {
            var (token, rest) = Point(pointer, raw.Path);
            value = rest.Count == 0 ? JsonNode.Parse(token.Value.GetRawText()) : Navigate(token, rest, raw.Path);
            aliasOf = rest.Count == 0 ? token.Path : null;
            type = raw.Type ?? (rest.Count == 0 ? token.Type : raw.GroupType);
        }
        else
        {
            type = raw.Type ?? raw.GroupType;
            value = Substitute(raw.Value?.DeepClone(), raw.Path);
        }

        if (type is null || !TokenTypes.All.Contains(type))
        {
            throw new DesignTokenException(type is null
                ? $"'{raw.Path}' has no $type: set it on the token or an enclosing group."
                : $"'{raw.Path}': '{type}' is not a DTCG type ({string.Join(", ", TokenTypes.All)}).");
        }

        (value, aliasOf) = ApplyContrast(raw, type, value, aliasOf);
        return Build(raw, type, value, aliasOf);
    }

    // A whole value that names another token, {group.token}.
    private static string? Alias(JsonNode? value) =>
        value is JsonValue text && text.TryGetValue<string>(out var s) && s.Length > 2 && s[0] == '{' && s[^1] == '}'
            && s.IndexOf('{', 1) < 0 ? s[1..^1] : null;

    private static string? Pointer(JsonNode? value) =>
        value is JsonObject obj && obj.Count == 1 && obj["$ref"] is JsonValue r && r.TryGetValue<string>(out var s) ? s : null;

    // #/color/primary/$value/components/0 -> the token color.primary and the rest [components, 0].
    private (DesignToken Token, List<string> Remainder) Point(string pointer, string from)
    {
        if (!pointer.StartsWith("#/", StringComparison.Ordinal))
        {
            throw new DesignTokenException($"'{from}': '$ref' must be a JSON pointer into this document (#/...).");
        }

        var parts = pointer[2..].Split('/').Select(p => p.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal)).ToList();
        var at = parts.IndexOf("$value");
        var tokenPath = string.Join('.', at < 0 ? parts : parts.Take(at));
        return (Resolve(tokenPath), at < 0 ? [] : parts.Skip(at + 1).ToList());
    }

    private static JsonNode? Navigate(DesignToken token, List<string> rest, string from)
    {
        var node = JsonNode.Parse(token.Value.GetRawText());
        foreach (var part in rest)
        {
            node = node switch
            {
                JsonObject obj when obj.TryGetPropertyValue(part, out var next) => next,
                JsonArray array when int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var i) && i < array.Count => array[i],
                _ => throw new DesignTokenException($"'{from}': '{token.Path}' has nothing at /{string.Join('/', rest)}."),
            };
        }

        return node?.DeepClone();
    }

    // Aliases inside a composite value (a shadow's color, a border's width) resolve to their targets' values.
    private JsonNode? Substitute(JsonNode? node, string from)
    {
        if (Alias(node) is { } target)
        {
            return JsonNode.Parse(Resolve(target).Value.GetRawText());
        }
        if (Pointer(node) is { } pointer)
        {
            var (token, rest) = Point(pointer, from);
            return rest.Count == 0 ? JsonNode.Parse(token.Value.GetRawText()) : Navigate(token, rest, from);
        }

        switch (node)
        {
            case JsonObject obj:
                foreach (var (name, child) in obj.ToList())
                {
                    obj[name] = Substitute(child?.DeepClone(), from);
                }
                break;
            case JsonArray array:
                for (var i = 0; i < array.Count; i++)
                {
                    array[i] = Substitute(array[i]?.DeepClone(), from);
                }
                break;
        }

        return node;
    }

    // "after" + "steps": an alias of a ramp step is placed a number of steps past another pick of the same ramp.
    // "minContrast" + "against": an alias of a ramp step moves along the ramp until it passes; anything else must pass.
    private (JsonNode? Value, string? AliasOf) ApplyContrast(RawToken raw, string type, JsonNode? value, string? aliasOf)
    {
        if (raw.Extensions?[TokenSet.ExtensionKey] is not JsonObject settings)
        {
            return (value, aliasOf);
        }
        if (settings["steps"] is not null && settings["after"] is null)
        {
            throw new DesignTokenException($"'{raw.Path}': \"steps\" needs \"after\".");
        }

        var startStep = settings["after"] is { } after ? StepAfter(raw, type, aliasOf, after, settings["steps"]) : (int?)null;
        if (settings["minContrast"] is not JsonValue min)
        {
            if (settings["minContrast"] is not null)
            {
                throw new DesignTokenException($"'{raw.Path}': minContrast must be a number between 1 and 21.");
            }
            if (startStep is not { } placed)
            {
                return (value, aliasOf);
            }

            var rampSource = _raw[aliasOf!].DerivedFrom!;
            var placedShade = ColorRamp.Generate(Resolve(rampSource).GetColor()).Single(s => s.Step == placed);
            return (JsonValue.Create(placedShade.Color.ToHex()), string.Create(CultureInfo.InvariantCulture, $"{rampSource}.{placed}"));
        }
        if (type != TokenTypes.Color || !min.TryGetValue<double>(out var ratio) || ratio is < 1 or > 21)
        {
            throw new DesignTokenException($"'{raw.Path}': minContrast applies to a color token and must be between 1 and 21.");
        }

        var against = AgainstColor(settings["against"], raw.Path);
        var color = DesignToken.ReadColor(Element(value), raw.Path);
        if (!color.IsOpaque)
        {
            throw new DesignTokenException($"'{raw.Path}': minContrast needs an opaque color.");
        }
        if (aliasOf is not null && _raw[aliasOf].DerivedFrom is { } source)
        {
            var from = startStep ?? _raw[aliasOf].Step;
            var ramp = ColorRamp.Generate(Resolve(source).GetColor());
            var shade = ColorRamp.FindContrasting(ramp, from, against, ratio)
                ?? throw new DesignTokenException(
                    $"'{raw.Path}': no step of '{source}' from {from} reaches {ratio}:1 against {against.ToHex()}.");
            return (JsonValue.Create(shade.Color.ToHex()), string.Create(CultureInfo.InvariantCulture, $"{source}.{shade.Step}"));
        }

        var actual = ColorContrast.Ratio(color, against);
        return actual >= ratio
            ? (value, aliasOf)
            : throw new DesignTokenException(string.Create(CultureInfo.InvariantCulture,
                $"'{raw.Path}' {color.ToHex()} has {actual:0.00}:1 against {against.ToHex()}, below the {ratio}:1 it requires."));
    }

    // The step "steps" (default 1; negative is lighter) past the step that "after" resolved to, on the same ramp.
    private int StepAfter(RawToken raw, string type, string? aliasOf, JsonNode after, JsonNode? stepsNode)
    {
        var afterPath = Alias(after) ?? throw new DesignTokenException($"'{raw.Path}': \"after\" must name a token as {{an.alias}}.");
        if (type != TokenTypes.Color || aliasOf is null || _raw[aliasOf].DerivedFrom is not { } source)
        {
            throw new DesignTokenException($"'{raw.Path}': \"after\" needs a $value that is an alias of a ramp step, such as {{brand.500}}.");
        }

        var steps = 1;
        if (stepsNode is not null && (stepsNode is not JsonValue number || !number.TryGetValue(out steps)))
        {
            throw new DesignTokenException($"'{raw.Path}': \"steps\" must be a whole number.");
        }

        var picked = Resolve(afterPath);
        if (picked.AliasOf is not { } pickedStep || !_raw.TryGetValue(pickedStep, out var pickedRaw) || pickedRaw.DerivedFrom != source)
        {
            throw new DesignTokenException($"'{raw.Path}': \"after\" '{afterPath}' is not a step of the '{source}' ramp.");
        }

        var index = ColorRamp.Steps.ToList().IndexOf(pickedRaw.Step) + steps;
        return index >= 0 && index < ColorRamp.Steps.Count
            ? ColorRamp.Steps[index]
            : throw new DesignTokenException(string.Create(CultureInfo.InvariantCulture,
                $"'{raw.Path}': {steps} step(s) past '{afterPath}' ({pickedRaw.Step}) is outside the '{source}' ramp."));
    }

    private TokenColor AgainstColor(JsonNode? against, string from)
    {
        if (Alias(against) is { } target)
        {
            var token = Resolve(target);
            return token.Type == TokenTypes.Color
                ? token.GetColor().WithoutAlpha()
                : throw new DesignTokenException($"'{from}': against '{target}' is not a color token.");
        }

        return against is JsonValue text && text.TryGetValue<string>(out var hex) && TokenColor.TryParseHex(hex, out var color)
            ? color.WithoutAlpha()
            : throw new DesignTokenException($"'{from}': minContrast needs \"against\": a hex color or {{an.alias}}.");
    }

    private static DesignToken Build(RawToken raw, string type, JsonNode? value, string? aliasOf)
    {
        var element = Element(value);
        Validate(raw.Path, type, element);
        var extensions = raw.Extensions?.ToDictionary(p => p.Key, p => Element(p.Value), StringComparer.Ordinal)
            ?? new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        return new(raw.Path, raw.Names, type, element,
            new TokenInfo(raw.Description, raw.Deprecated, aliasOf, raw.DerivedFrom is not null, raw.IsRoot, extensions));
    }

    private static JsonElement Element(JsonNode? node)
    {
        using var document = JsonDocument.Parse(node?.ToJsonString() ?? "null");
        return document.RootElement.Clone();
    }

    private static void Validate(string path, string type, JsonElement value)
    {
        switch (type)
        {
            case TokenTypes.Color:
                DesignToken.ReadColor(value, path);
                break;
            case TokenTypes.Dimension:
                DesignToken.ReadMeasure(value, path, "px", "rem");
                break;
            case TokenTypes.Duration:
                DesignToken.ReadMeasure(value, path, "ms", "s");
                break;
            case TokenTypes.FontFamily:
                DesignToken.ReadFontFamily(value, path);
                break;
            case TokenTypes.FontWeight:
                DesignToken.ReadFontWeight(value, path);
                break;
            case TokenTypes.CubicBezier:
                DesignToken.ReadCubicBezier(value, path);
                break;
            case TokenTypes.Number when value.ValueKind != JsonValueKind.Number:
                throw new DesignTokenException($"'{path}' is not a number.");
            case TokenTypes.StrokeStyle when value.ValueKind is not (JsonValueKind.String or JsonValueKind.Object):
                throw new DesignTokenException($"'{path}' is not a stroke style.");
            default:
                if (TokenTypes.IsComposite(type) && value.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
                {
                    throw new DesignTokenException($"'{path}': a {type} value is an object.");
                }
                break;
        }
    }

    private static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static string? Deprecation(JsonNode? node, string path) => node switch
    {
        null => null,
        JsonValue v when v.TryGetValue<bool>(out var flag) => flag ? string.Empty : null,
        JsonValue v when v.TryGetValue<string>(out var note) => note,
        _ => throw new DesignTokenException($"'{path}.$deprecated' must be true, false or a note."),
    };

    private sealed record RawToken(
        string Path,
        IReadOnlyList<string> Names,
        JsonNode? Value,
        string? Type,
        string? GroupType,
        string? Description,
        string? Deprecated,
        bool IsRoot,
        JsonObject? Extensions)
    {
        public string? DerivedFrom { get; init; }

        public int Step { get; init; }
    }
}
