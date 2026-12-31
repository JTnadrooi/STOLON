using AsitLib.CommandLine;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static DiscordRPC.User;

namespace STOLON
{
    public abstract class CommandFlag
    {
        public virtual bool IsWeak => true;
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

        /// <summary>
        /// Determines whether the currently active flag can be replaced/cleared.
        /// </summary>
        private bool CanOverrideActiveFlag(Type[]? overridableFlagTypes)
        {
            if (ActiveFlag is null || ActiveFlag.IsWeak)
                return true;

            Logging.Log($">active flag is strongly active, checking if it can be overridden.");

            bool canOverride = false;
            if (overridableFlagTypes is not null)
                canOverride = overridableFlagTypes.Any(t => t == ActiveFlag.GetType());

            if (canOverride)
                Logging.Log($"<active flag match found, override allowed.");
            else
                Logging.Log($"<active flag match not found, override disallowed.");

            return canOverride;
        }

        public bool TrySetFlag<TFlag>(TFlag flag, Type[]? overridableFlagTypes = null) where TFlag : CommandFlag
        {
            Logging.Log($">setting flag of {flag.GetType()}.");

            if (!CanOverrideActiveFlag(overridableFlagTypes))
            {
                Logging.Fail();
                return false;
            }

            Logging.Success();

            ActiveFlag = flag;
            return true;
        }

        public TFlag SetFlag<TFlag>(TFlag flag, Type[]? overridableFlagTypes = null) where TFlag : CommandFlag
        {
            if (!TrySetFlag(flag, overridableFlagTypes))
                throw new FlagCommandException($"Cannot override flag of type '{ActiveFlag!.GetType()}'");

            return (TFlag)ActiveFlag!;
        }

        public bool TryClearFlag(Type[]? overridableFlagTypes = null)
        {
            Logging.Log($">clearing active flag of type {ActiveFlag?.GetType().ToString() ?? StringHelpers.NULL_STRING}.");

            if (!CanOverrideActiveFlag(overridableFlagTypes))
            {
                Logging.Fail();
                return false;
            }

            Logging.Success();

            ActiveFlag = null;
            return true;
        }

        public void ClearFlag(Type[]? overridableFlagTypes = null)
        {
            if (!TryClearFlag(overridableFlagTypes))
                throw new FlagCommandException($"Cannot clear flag of type '{ActiveFlag!.GetType()}'");
        }

        //public void ForceClearFlag()
        //{
        //    Logging.Log($">force clearing active flag of type {ActiveFlag?.GetType().ToString() ?? StringHelpers.NULL_STRING}.");
        //    ActiveFlag = null;
        //    Logging.Success();
        //}

        //public TFlag ForceSetFlag<TFlag>(TFlag flag) where TFlag : CommandFlag
        //{
        //    Logging.Log($">force setting active flag of type {ActiveFlag?.GetType().ToString() ?? StringHelpers.NULL_STRING}.");
        //    ActiveFlag = flag;
        //    Logging.Success();
        //    return (TFlag)ActiveFlag!;
        //}
    }
}