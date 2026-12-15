using MasonLab.DesignTokens.Tool;

// The format picker needs a person at a terminal; CI and pipes get an error naming --format instead.
var interactive = !Console.IsInputRedirected && !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("CI") is null;
return Cli.Run(args, Console.Out, Console.Error, interactive ? Cli.Pick : null);
