using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;

namespace STOLON
{
    [Dependency(ServiceLifetime.Singleton)]
    public sealed class MoveProviderRegistry
    {
        private readonly FrozenDictionary<Type, MoveProvider> _byType;
        private readonly FrozenDictionary<string, MoveProvider> _byId;

        public MoveProviderRegistry(IEnumerable<MoveProvider> providers)
        {
            List<MoveProvider> list = providers.ToList();

            _byType = list.ToFrozenDictionary(p => p.GetType());
            _byId = list.ToFrozenDictionary(p => p.Id);
        }

        public T Get<T>() where T : MoveProvider => (T)_byType[typeof(T)];
        public MoveProvider GetById(string id) => _byId[id];
    }
}