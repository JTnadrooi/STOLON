using AsitLib.CommandLine;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public abstract class CommandFlag
    {

    }

    [Dependency(ServiceLifetime.Singleton)]
    public sealed class CommandManager
    {
        private readonly Lazy<Shell> _shell;

        public CommandEngine Engine { get; }

        /// <summary>
        /// Gets the currently active <see cref="CommandFlag"/> or <see langword="null"/> if no flag is active.
        /// </summary>
        public CommandFlag? ActiveFlag { get; private set; }

        public CommandManager(CommandEngine engine, Lazy<Shell> shell)
        {
            Engine = engine;
            _shell = shell;

            ActiveFlag = null;
        }

        public bool TryExecute(string command, [NotNullWhen(true)] out CommandResult? result, [NotNullWhen(false)] out CommandException? commandException)
        {
            try
            {
                try
                {
                    result = Engine.Execute(command);
                }
                catch (TargetInvocationException e)
                {
                    throw e.InnerException!;
                }

                if (!result.IsVoid)
                {
                    _shell.Value.WriteLine(result.ToOutputString());
                }

                commandException = null;
                return true;
            }
            catch (CommandNotFoundException e)
            {
                commandException = e;
                _shell.Value.WriteLine($"'{e.CommandId}' is not recognized as an internal or external command, operable program or batch file.");
            }
            catch (CommandException e)
            {
                commandException = e;
                _shell.Value.WriteLine("EX: " + e.Message);
            }

            result = null;
            return false;
        }

        public TFlag SetFlag<TFlag>() where TFlag : CommandFlag, new() => (TFlag)SetFlag(typeof(TFlag));
        public object SetFlag(Type flagType)
        {
            if (!flagType.IsAssignableTo<CommandFlag>()) throw new ArgumentException("Invalid flagtype.", nameof(flagType));

            return SetFlag((CommandFlag)Activator.CreateInstance(flagType)!);
        }

        public TFlag SetFlag<TFlag>(TFlag flag) where TFlag : CommandFlag
        {
            ActiveFlag = flag;

            return (TFlag)ActiveFlag;
        }

        /// <summary>
        /// Clears the currently active <see cref="CommandFlag"/>. (Sets <see cref="ActiveFlag"/> to <see langword="null"/>.)
        /// </summary>
        public void ClearFlag()
        {
            ActiveFlag = null;
        }

        /// <summary>
        /// Resets the currently active <see cref="CommandFlag"/>.
        /// 
        /// <code>SetFlag(ActiveFlag.GetType());</code>
        /// </summary>
        public void ResetFlag()
        {
            SetFlag(ActiveFlag.GetType());
        }
    }
}