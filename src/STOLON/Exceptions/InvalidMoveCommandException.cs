using AsitLib.CommandLine;

namespace STOLON
{
    public class InvalidMoveCommandException : CommandException
    {
        public InvalidMoveCommandException(string message) : base(message)
        {
        }
    }
}