using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public static class Logging
    {
        private static IThreadSafeRichLogger? _logger;

        public static void Initialize(IThreadSafeRichLogger? logger)
        {
            _logger = logger;
        }

        public static bool IsInitialized => _logger is not null;

        [DisallowNull]
        public static bool? Freeze
        {
            get => _logger?.Freeze;
            set { if (_logger is not null) _logger.Freeze = value.HasValue ? value.Value : throw new ArgumentNullException(nameof(value)); }
        }

        [DisallowNull]
        public static bool? Silent
        {
            get => _logger?.Silent;
            set { if (_logger is not null) _logger.Silent = value.HasValue ? value.Value : throw new ArgumentNullException(nameof(value)); }
        }

        public static TextWriter? Out => _logger?.Out;

        public static ILoggingStyle? Style
        {
            get => _logger?.Style;
            set { if (_logger is not null) _logger.Style = value!; }
        }

        public static void Log(string? msg, ReadOnlySpan<object?> displays = default)
        {
            _logger?.Log(msg, displays);
        }

        public static void Error(string msg, ReadOnlySpan<object?> displays = default)
            => _logger?.Error(msg, displays);

        public static void Warn(string msg, ReadOnlySpan<object?> displays = default)
            => _logger?.Warn(msg, displays);

        public static void Fail(string? msg = null)
            => _logger?.Fail(msg);

        public static void Success(string? msg = null)
            => _logger?.Success(msg);


        public static void LogThreadSafe(string? msg, ReadOnlySpan<object?> displays = default)
            => _logger?.LogThreadSafe(msg, displays);

        public static void ErrorThreadSafe(string msg, ReadOnlySpan<object?> displays = default)
            => _logger?.ErrorThreadSafe(msg, displays);

        public static void WarnThreadSafe(string msg, ReadOnlySpan<object?> displays = default)
            => _logger?.WarnThreadSafe(msg, displays);
    }
}
