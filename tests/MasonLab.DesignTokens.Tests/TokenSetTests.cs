namespace MasonLab.DesignTokens.Tests;

public class TokenSetTests
{
    [Fact]
    public void Group_type_and_aliases_resolve()
    {
        var tokens = TokenSet.Parse("""
            {
              "color": {
                "$type": "color",
                "blue": { "$value": "#2563eb" },
                "primary": { "$value": "{color.blue}", "$description": "Brand." }
              },
              "space": { "md": { "$type": "dimension", "$value": { "value": 8, "unit": "px" } } }
            }
            """);

        var primary = tokens["color.primary"];
        Assert.Equal(TokenTypes.Color, primary.Type);
        Assert.Equal("#2563eb", primary.GetColor().ToHex());
        Assert.Equal("color.blue", primary.AliasOf);
        Assert.Equal("Brand.", primary.Description);
        Assert.Equal(new TokenMeasure(8, "px"), tokens["space.md"].GetDimension());
        Assert.Equal(["color.blue", "color.primary", "space.md"], tokens.Select(t => t.Path));
    }

    [Fact]
    public void An_alias_takes_its_targets_type()
    {
        var tokens = TokenSet.Parse("""{ "a": { "$type": "number", "$value": 2 }, "b": { "$value": "{a}" } }""");

        Assert.Equal(2, tokens["b"].GetNumber());
    }

    [Fact]
    public void Legacy_string_dimensions_and_durations_still_read()
    {
        var tokens = TokenSet.Parse("""
            { "r": { "$type": "dimension", "$value": "0.5rem" }, "t": { "$type": "duration", "$value": "0.2s" } }
            """);

        Assert.Equal(new TokenMeasure(0.5, "rem"), tokens["r"].GetDimension());
        Assert.Equal(200, tokens["t"].GetDuration().Milliseconds);
    }

    [Fact]
    public void Srgb_component_colors_convert()
    {
        var tokens = TokenSet.Parse("""
            { "c": { "$type": "color", "$value": { "colorSpace": "srgb", "components": [1, 0.5, 0], "alpha": 0.5 } } }
            """);

        Assert.Equal("#ff800080", tokens["c"].GetColor().ToHex());
    }

    [Fact]
    public void Other_color_spaces_use_their_hex_fallback()
    {
        var tokens = TokenSet.Parse("""
            { "c": { "$type": "color", "$value": { "colorSpace": "oklch", "components": [0.6, 0.2, 260], "hex": "#3b82f6" } } }
            """);

        Assert.Equal("#3b82f6", tokens["c"].GetColor().ToHex());
    }

    [Fact]
    public void A_ramp_extension_derives_eleven_steps_after_its_color()
    {
        var tokens = TokenSet.Parse("""
            { "brand": { "$type": "color", "$value": "#2563eb", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
              "link": { "$value": "{brand.700}" } }
            """);

        Assert.Equal(13, tokens.Count);
        Assert.Equal("#1a45a5", tokens["link"].GetColor().ToHex());
        Assert.True(tokens["brand.50"].IsDerived);
        Assert.Equal(["brand-50"], tokens["brand.50"].NameSegments);
        Assert.Equal("brand.950", tokens[11].Path);
    }

    [Fact]
    public void MinContrast_moves_a_ramp_alias_until_it_passes()
    {
        var tokens = TokenSet.Parse("""
            { "c": { "$type": "color",
                "green": { "$value": "#10b981", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
                "button": { "$value": "{c.green.500}", "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "#ffffff" } } } } }
            """);

        Assert.Equal("#0b825a", tokens["c.button"].GetColor().ToHex());
        Assert.Equal("c.green.700", tokens["c.button"].AliasOf);
    }

    [Fact]
    public void After_places_a_pick_steps_past_another_pick_of_the_same_ramp()
    {
        var tokens = TokenSet.Parse("""
            { "c": { "$type": "color",
                "green": { "$value": "#10b981", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
                "base": { "$value": "{c.green.500}", "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "#ffffff" } } },
                "hover": { "$value": "{c.green.500}", "$extensions": { "one.masonlab.tokens": { "after": "{c.base}" } } },
                "active": { "$value": "{c.green.500}", "$extensions": { "one.masonlab.tokens": { "after": "{c.base}", "steps": 2 } } },
                "soft": { "$value": "{c.green.500}", "$extensions": { "one.masonlab.tokens": { "after": "{c.base}", "steps": -2 } } } } }
            """);

        Assert.Equal("c.green.700", tokens["c.base"].AliasOf);
        Assert.Equal("c.green.800", tokens["c.hover"].AliasOf);
        Assert.Equal("c.green.900", tokens["c.active"].AliasOf);
        Assert.Equal("c.green.500", tokens["c.soft"].AliasOf);
        Assert.Equal(tokens["c.green.800"].GetColor().ToHex(), tokens["c.hover"].GetColor().ToHex());
    }

    [Fact]
    public void After_with_minContrast_searches_from_the_placed_step()
    {
        var tokens = TokenSet.Parse("""
            { "c": { "$type": "color",
                "green": { "$value": "#10b981", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
                "base": { "$value": "{c.green.500}" },
                "label": { "$value": "{c.green.500}", "$extensions": { "one.masonlab.tokens": { "after": "{c.base}", "steps": -4, "minContrast": 4.5, "against": "#ffffff" } } } } }
            """);

        Assert.Equal("c.green.700", tokens["c.label"].AliasOf);
    }

    [Theory]
    [InlineData("\"after\": \"{c.base}\", \"steps\": 6", "6 step(s) past 'c.base' (500) is outside the 'c.green' ramp")]
    [InlineData("\"after\": \"{c.other}\"", "\"after\" 'c.other' is not a step of the 'c.green' ramp")]
    [InlineData("\"steps\": 1", "\"steps\" needs \"after\"")]
    [InlineData("\"after\": \"{c.base}\", \"steps\": 1.5", "\"steps\" must be a whole number")]
    public void After_names_what_is_wrong(string settings, string message)
    {
        var ex = Assert.Throws<DesignTokenException>(() => TokenSet.Parse($$"""
            { "c": { "$type": "color",
                "green": { "$value": "#10b981", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
                "red": { "$value": "#ef4444", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
                "base": { "$value": "{c.green.500}" },
                "other": { "$value": "{c.red.500}" },
                "hover": { "$value": "{c.green.500}", "$extensions": { "one.masonlab.tokens": { {{settings}} } } } } }
            """));

        Assert.Contains(message, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MinContrast_fails_a_plain_color_below_the_ratio()
    {
        var ex = Assert.Throws<DesignTokenException>(() => TokenSet.Parse("""
            { "c": { "$type": "color",
                "bg": { "$value": "#ffffff" },
                "muted": { "$value": "#999999", "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{c.bg}" } } } } }
            """));

        Assert.Contains("'c.muted' #999999 has 2.85:1 against #ffffff", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Root_tokens_name_their_group()
    {
        var tokens = TokenSet.Parse("""
            { "accent": { "$type": "color", "$root": { "$value": "#ff0000" }, "light": { "$value": "#ff8080" } },
              "ring": { "$type": "color", "$value": "{accent.$root}" } }
            """);

        Assert.True(tokens["accent.$root"].IsRoot);
        Assert.Equal(["accent"], tokens["accent.$root"].NameSegments);
        Assert.Equal("#ff0000", tokens["ring"].GetColor().ToHex());
    }

    [Fact]
    public void Extends_copies_a_group_and_lets_local_tokens_win()
    {
        var tokens = TokenSet.Parse("""
            { "light": { "$type": "color", "bg": { "$value": "#ffffff" }, "fg": { "$value": "#000000" } },
              "dim": { "$extends": "{light}", "bg": { "$value": "#eeeeee" } } }
            """);

        Assert.Equal("#eeeeee", tokens["dim.bg"].GetColor().ToHex());
        Assert.Equal("#000000", tokens["dim.fg"].GetColor().ToHex());
    }

    [Fact]
    public void Json_pointer_references_resolve_whole_and_partial()
    {
        var tokens = TokenSet.Parse("""
            { "base": { "$type": "color", "$value": { "colorSpace": "srgb", "components": [0, 0, 1] } },
              "copy": { "$value": { "$ref": "#/base/$value" } },
              "blue": { "$type": "number", "$value": { "$ref": "#/base/$value/components/2" } } }
            """);

        Assert.Equal("#0000ff", tokens["copy"].GetColor().ToHex());
        Assert.Equal(1, tokens["blue"].GetNumber());
    }

    [Fact]
    public void Aliases_inside_composites_resolve()
    {
        var tokens = TokenSet.Parse("""
            { "black": { "$type": "color", "$value": "#000000" },
              "shadow": { "$type": "shadow", "$value": { "color": "{black}", "offsetX": { "value": 0, "unit": "px" },
                "offsetY": { "value": 1, "unit": "px" }, "blur": { "value": 2, "unit": "px" }, "spread": { "value": 0, "unit": "px" } } } }
            """);

        Assert.Equal("#000000", tokens["shadow"].Value.GetProperty("color").GetString());
    }

    [Fact]
    public void Later_documents_override_earlier_ones()
    {
        var tokens = TokenSet.Parse([
            """{ "c": { "$type": "color", "a": { "$value": "#111111" }, "b": { "$value": "#222222" } } }""",
            """{ "c": { "a": { "$value": "#333333" } } }""",
        ]);

        Assert.Equal("#333333", tokens["c.a"].GetColor().ToHex());
        Assert.Equal("#222222", tokens["c.b"].GetColor().ToHex());
    }

    [Fact]
    public void Deprecation_is_inherited_from_the_group()
    {
        var tokens = TokenSet.Parse("""
            { "old": { "$type": "number", "$deprecated": "Use new.", "a": { "$value": 1 } }, "b": { "$type": "number", "$value": 2, "$deprecated": true } }
            """);

        Assert.Equal("Use new.", tokens["old.a"].Deprecated);
        Assert.Equal(string.Empty, tokens["b"].Deprecated);
    }

    [Theory]
    [InlineData("""{ "a": { "$type": "color", "$value": "{b}" }, "b": { "$type": "color", "$value": "{a}" } }""", "Alias loop: a -> b -> a")]
    [InlineData("""{ "a": { "$type": "color", "$value": "{nope}" } }""", "'a' refers to 'nope', which is not a token")]
    [InlineData("""{ "a": { "$value": "#ffffff" } }""", "'a' has no $type")]
    [InlineData("""{ "a": { "$type": "colour", "$value": "#ffffff" } }""", "'colour' is not a DTCG type")]
    [InlineData("""{ "a": { "$type": "color", "$value": "red" } }""", "'a' is not a hex color")]
    [InlineData("""{ "a": { "$type": "dimension", "$value": { "value": 1, "unit": "em" } } }""", "unit 'em' is not one of px, rem")]
    [InlineData("""{ "a": { "$type": "number", "$value": 1 }, "b": { "$type": "color", "$value": "{a}" } }""", "'b' is a color token but aliases the number token 'a'")]
    [InlineData("""{ "a": 1 }""", "'a' is neither a token")]
    [InlineData("""{ "g": { "$extends": "{g}" } }""", "'g' extends itself")]
    [InlineData("""{ "a": { "$type": "fontWeight", "$value": "heavyish" } }""", "'a' is not a font weight")]
    [InlineData("""{ "a": { "$type": "cubicBezier", "$value": [2, 0, 0, 1] } }""", "x values of a cubic bezier")]
    public void Invalid_tokens_fail_with_the_path(string json, string message)
    {
        var ex = Assert.Throws<DesignTokenException>(() => TokenSet.Parse(json));

        Assert.Contains(message, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Typed_getters_refuse_another_type()
    {
        var tokens = TokenSet.Parse("""{ "a": { "$type": "number", "$value": 1 } }""");

        Assert.Throws<InvalidOperationException>(() => tokens["a"].GetColor());
    }

    [Fact]
    public void Font_weight_names_map_to_numbers() =>
        Assert.Equal(600, TokenSet.Parse("""{ "w": { "$type": "fontWeight", "$value": "semi-bold" } }""")["w"].GetFontWeight());
}
