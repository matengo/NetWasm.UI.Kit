namespace NwUi.Cli;

/// <summary>An error to show to the user without a stack trace.</summary>
internal sealed class CliException(string message) : Exception(message);
