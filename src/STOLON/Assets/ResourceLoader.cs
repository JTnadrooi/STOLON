using System.Collections.Concurrent;
using System.Collections.Frozen;

namespace STOLON
{
    public interface IResourceLoader<TContent>
    {
        public FrozenDictionary<string, TContent> GetResources();
    }

    public abstract class ParallelResourceLoader<TContent> : IResourceLoader<TContent>
    {
        public abstract TContent LoadItem(string item);
        public abstract string[] GetItems();
        public abstract string GetId(string item);

        private readonly bool _multicore;
        private readonly ConcurrentDictionary<string, TContent> _resources;

        private readonly IThreadSafeRichLogger _logger;

        public ParallelResourceLoader(IThreadSafeRichLogger logger, bool multicore = true)
        {
            _logger = logger;

            _multicore = multicore;
            _resources = new ConcurrentDictionary<string, TContent>();
        }

        public FrozenDictionary<string, TContent> GetResources()
        {
            Logging.Log($">[s]loading data of type '{typeof(TContent).Name}' in parallel.");
            Logging.Log($">getting items..");

            string[] items = GetItems();
            foreach (string item in items)
            {
                Logging.Log("found item: " + item);
            }

            Logging.Success();
            Logging.Log($">loading resources.");

            Parallel.ForEach(items, item =>
            {
                string toLoadId = GetId(item);
                Logging.LogThreadSafe($"loading resource from '{item}' as '{toLoadId}'.");
                TContent loaderResult = LoadItem(item);
                _resources[toLoadId] = loaderResult;
                Logging.LogThreadSafe($"succesfully loaded resource from '{item}' as '{toLoadId}'.");
            });

            Logging.Success();
            Logging.Success(_resources.Values.Count + " assets loaded.");

            return _resources.ToFrozenDictionary();
        }
    }

    public abstract class SequentialResourceLoader<TContent> : IResourceLoader<TContent>
    {
        public abstract TContent LoadItem(string item);
        public abstract string[] GetItems();
        public abstract string GetId(string item);

        private readonly bool _multicore;
        private readonly Dictionary<string, TContent> _resources;



        public SequentialResourceLoader(bool multicore = true)
        {
            _multicore = multicore;
            _resources = new Dictionary<string, TContent>();
        }

        public FrozenDictionary<string, TContent> GetResources()
        {
            Logging.Log($">[s]loading data of type '{typeof(TContent).Name}' in sequence.");
            Logging.Log($">getting items..");

            string[] items = GetItems();
            foreach (string item in items)
            {
                Logging.Log("found item: " + item);
            }

            Logging.Success();
            Logging.Log($">loading resources.");

            foreach (string item in items)
            {
                string toLoadId = GetId(item);
                Logging.Log($">loading resource from '{item}' as '{toLoadId}'.");
                TContent loaderResult = LoadItem(item);
                _resources[toLoadId] = loaderResult;
                Logging.Success();
            }
            Logging.Success();

            Logging.Success(_resources.Values.Count + " assets loaded.");

            return _resources.ToFrozenDictionary();
        }
    }
}
