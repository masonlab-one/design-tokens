namespace MasonLab.DesignTokens.Tool;

/// <summary>The files `design-tokens init` writes, the same as samples/basic in the repository.</summary>
internal static class Starter
{
    public const string Tokens = """
        {
          "color": {
            "$type": "color",
            "brand": {
              "$value": "#2563eb",
              "$description": "The brand color. Its 50-950 ramp is derived as color.brand.50 to color.brand.950.",
              "$extensions": { "one.masonlab.tokens": { "ramp": true } }
            },
            "onBrand": { "$value": "#ffffff", "$description": "Text on brand-filled buttons." },
            "button": {
              "$value": "{color.brand.500}",
              "$description": "Button fill: brand 500, or the first darker step that gives its text 4.5:1.",
              "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{color.onBrand}" } }
            },
            "surface": { "$value": "#ffffff" },
            "text": {
              "$value": "#0f172a",
              "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{color.surface}" } }
            },
            "danger": { "$value": { "colorSpace": "srgb", "components": [0.8627, 0.149, 0.149], "hex": "#dc2626" } }
          },
          "dark": {
            "$description": "Dark-scheme overrides: the same names under dark, emitted in the .dark block.",
            "color": {
              "$type": "color",
              "surface": { "$value": "#18181b" },
              "text": { "$value": "#fafafa" },
              "button": {
                "$value": "{color.brand.400}",
                "$description": "Brand 400, or the first lighter step that keeps 4.5:1 with the dark surface used as its text.",
                "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{dark.color.surface}" } }
              }
            }
          },
          "radius": {
            "$type": "dimension",
            "md": { "$value": { "value": 6, "unit": "px" } },
            "lg": { "$value": { "value": 0.75, "unit": "rem" } }
          },
          "font": {
            "$type": "fontFamily",
            "sans": { "$value": ["Inter", "Segoe UI", "system-ui", "sans-serif"] }
          },
          "fontWeight": {
            "$type": "fontWeight",
            "bold": { "$value": "bold" }
          },
          "motion": {
            "fast": { "$type": "duration", "$value": { "value": 200, "unit": "ms" } },
            "ease": { "$type": "cubicBezier", "$value": [0.4, 0, 0.2, 1] }
          }
        }
        """ + "\n";

    public const string Config = """
        {
          "tokens": "tokens.json",
          "outputs": [
            {
              "format": "css",
              "path": "out/tokens.css",
              "useVariables": true,
              "blocks": [
                { "selector": ":root", "exclude": "dark" },
                { "selector": ".dark", "include": "dark", "strip": "dark" }
              ]
            },
            { "format": "tailwind", "path": "out/tailwind.theme.css", "include": ["color", "radius", "font", "fontWeight"] },
            { "format": "csharp", "path": "out/DesignTokens.cs", "namespace": "MyApp.Theme", "exclude": "dark" },
            { "format": "typescript", "path": "out/tokens.ts" },
            { "format": "bootstrap", "path": "out/_bootstrap-theme.scss" },
            { "format": "mui", "path": "out/mui-theme.ts" }
          ]
        }
        """ + "\n";
}
