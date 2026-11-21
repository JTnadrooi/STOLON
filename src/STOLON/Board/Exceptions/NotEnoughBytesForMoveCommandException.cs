namespace STOLON
{
    public class NotEnoughBytesForMoveCommandException : InvalidMoveCommandException
    {
        public NotEnoughBytesForMoveCommandException(string message = "Not enough bytes remaining.") : base(message)
        {
        }
    }
}