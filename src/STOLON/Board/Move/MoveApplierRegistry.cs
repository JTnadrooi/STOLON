using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    [Dependency(ServiceLifetime.Singleton)]
    public sealed class MoveApplierRegistry
    {
        private readonly FrozenDictionary<int, MoveApplier> _byCode;
        private readonly FrozenDictionary<Type, MoveApplier> _byType;

        public MoveApplierRegistry(IEnumerable<MoveApplier> appliers)
        {
            ArgumentNullException.ThrowIfNull(appliers);

            List<MoveApplier> list = appliers.ToList();

            _byCode = list.ToFrozenDictionary(a => a.TypeCode);
            _byType = list.ToFrozenDictionary(a => a.GetType());
        }

        public MoveApplier GetByCode(int code) => _byCode[code];
        public T Get<T>() where T : MoveApplier => (T)_byType[typeof(T)];
    }
}
