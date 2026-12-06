using System;

namespace Server.Envir.Commands.Command
{
    public interface ICommand
    {
        string VALUE { get; }
        bool Matches(string upperCommand) => string.Equals(VALUE, upperCommand, StringComparison.Ordinal);
    }
}
