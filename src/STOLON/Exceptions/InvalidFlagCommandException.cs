using AsitLib.CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class InvalidFlagCommandException : FlagCommandException
    {
        public InvalidFlagCommandException(string message) : base(message)
        {

        }

        public InvalidFlagCommandException(Type requiredFlagType, CommandFlag? activeFlag) : base(
            activeFlag is null
                ? $"Required flag of type '{requiredFlagType}' not active. (No flags are)"
                : $"Required flag of type '{requiredFlagType}' does not match active flag of type '{activeFlag.GetType()}'."
            )
        {

        }
    }
}
