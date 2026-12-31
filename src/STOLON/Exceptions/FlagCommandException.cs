using AsitLib.CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class FlagCommandException : CommandException
    {
        public FlagCommandException(string message) : base(message)
        {
        }
    }
}
