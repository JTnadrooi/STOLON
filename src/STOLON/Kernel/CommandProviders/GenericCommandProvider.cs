using AsitLib.CommandLine;
using System.ComponentModel.DataAnnotations;

namespace STOLON
{
    public class GenericCommandProvider : CommandProvider
    {
        private readonly CommandManager _commandManager;
        private readonly Shell _shell;
        private readonly EntityDefinition[] _entityDefinitions;
        private readonly DialogueManager _dialogueManager;

        public GenericCommandProvider(CommandManager commandManager, Shell shell, EntityDefinition[] entityDefinitions, DialogueManager dialogueManager) : base("generic") // way too long id but it shoulden't be typed by the user.
        {
            _commandManager = commandManager;
            _shell = shell;
            _entityDefinitions = entityDefinitions;
            _dialogueManager = dialogueManager;
        }

        [KernelCommand("Prints the reality version.", Aliases = ["v"], Id = "version", IsGenericFlag = true)] // not the game version, lore version.
        public void GetVersion() => _shell.WriteLine($"revise--1236979249_sto+a");

        [KernelCommand(".", Id = "flag", IsExternal = true)]
        public void GetActiveFlag()
        {
            if (_commandManager.ActiveFlag is not null)
            {
                _shell.WriteLine(_commandManager.ActiveFlag.ToString()!);
            }
            else throw new CommandException("No flag active.");
        }

        [KernelCommand(".", Id = "entity", Aliases = ["e"])]
        public void ShowEntity([EntityId] string? id)
        {
            if (id is null)
            {
                _shell.WriteLine("Available entities:");
                _shell.WriteLine(_entityDefinitions.Select(e => e.Id).ToJoinedString("\n"));
            }
            else
            {
                EntityDefinition entityDefinition = _entityDefinitions.First(e => e.Id == id);
                _shell.WriteEntityDefinition(entityDefinition);
                _shell.WriteLine("Desc: " + entityDefinition.Description);

                DialoguePool? dialogue = entityDefinition.GetDialoguePoolOnSelect();
                if (dialogue is not null)
                {
                    _dialogueManager.Speak(dialogue);
                }
            }
        }
    }
}
