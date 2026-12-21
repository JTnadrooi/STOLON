using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    [Dependency(ServiceLifetime.Singleton)]
    public sealed class MoveHandlerRegistry
    {
        private readonly FrozenDictionary<int, MoveHandler> _byCode;
        private readonly FrozenDictionary<Type, MoveHandler> _byType;

        public MoveHandlerRegistry(IEnumerable<MoveHandler> handlers)
        {
            List<MoveHandler> list = handlers.ToList();

            _byCode = list.ToFrozenDictionary(a => a.TypeCode);
            _byType = list.ToFrozenDictionary(a => a.GetType());
        }

        public MoveHandler GetByCode(int code) => _byCode[code];
        public T Get<T>() where T : MoveHandler => (T)_byType[typeof(T)];
    }
}
