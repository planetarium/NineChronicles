using System;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Libplanet.Crypto;
using UnityEngine;

namespace Nekoyume.Helper
{
    /// <summary>
    /// Reads the private key from stdin as early as possible (before scene
    /// load), after making the process non-dumpable on Linux. The launcher
    /// writes exactly 32 raw bytes and closes the pipe.
    ///
    /// Reading before Game.Awake shortens the window where the key sits in
    /// the pipe and the process is still dumpable.
    /// </summary>
    public static class StdinPrivateKey
    {
        private const string Flag = "--private-key-stdin";
        private const int DefaultTimeoutMs = 3000;

        private static PrivateKey _key;
        private static Exception _error;
        private static bool _attempted;

        public static PrivateKey Key => _key;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            ProcessSecurity.HardenCurrentProcess();
            if (!HasFlag())
            {
                return;
            }

            try
            {
                Load();
            }
            catch (Exception e)
            {
                var message = $"[StdinPrivateKey] Fatal: {e.Message}";
                try
                {
                    Console.Error.WriteLine(message);
                }
                catch
                {
                    // GUI player may not have a usable stderr.
                }

                try
                {
                    UnityEngine.Debug.LogError(message);
                }
                catch
                {
                    // Logging must not prevent the fail-fast exit.
                }

#if !UNITY_EDITOR
                // Application.Quit() during SubsystemRegistration can SIGSEGV
                // in the standalone player; Environment.Exit is the reliable
                // fail-fast path here.
                Environment.Exit(1);
#endif
            }
        }

        public static PrivateKey Load()
        {
            if (_attempted)
            {
                if (_error is not null)
                {
                    throw new InvalidOperationException(
                        "Failed to read --private-key-stdin.", _error);
                }

                return _key;
            }

            _attempted = true;
            if (!HasFlag())
            {
                return null;
            }

            if (!IsStdinPipe())
            {
                _error = new InvalidOperationException(
                    "--private-key-stdin requires stdin to be a pipe with 32 raw bytes.");
                throw _error;
            }

            try
            {
                using var stdin = Console.OpenStandardInput();
                _key = LoadFromStream(stdin, DefaultTimeoutMs);
                return _key;
            }
            catch (Exception e)
            {
                _error ??= e;
                throw;
            }
        }

        internal static PrivateKey LoadFromStream(Stream stream, int timeoutMs = DefaultTimeoutMs)
        {
            if (stream is null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            var buffer = new byte[32];
            try
            {
                var task = Task.Run(() =>
                {
                    var read = 0;
                    while (read < buffer.Length)
                    {
                        var n = stream.Read(buffer, read, buffer.Length - read);
                        if (n <= 0)
                        {
                            throw new EndOfStreamException(
                                $"stdin ended after {read} of {buffer.Length} bytes.");
                        }

                        read += n;
                    }
                });

                try
                {
                    if (!task.Wait(timeoutMs))
                    {
                        _ = task.ContinueWith(
                            t => { _ = t.Exception; },
                            TaskContinuationOptions.OnlyOnFaulted);
                        throw new TimeoutException(
                            $"stdin did not provide 32 bytes within {timeoutMs}ms.");
                    }
                }
                catch (AggregateException e) when (e.InnerException is not null)
                {
                    ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                    throw;
                }

                return new PrivateKey(buffer);
            }
            finally
            {
                Array.Clear(buffer, 0, buffer.Length);
            }
        }

        private static bool HasFlag()
        {
            return Environment.GetCommandLineArgs().Any(arg =>
                arg.Equals(Flag, StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith(Flag + "=", StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsStdinPipe()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var handle = GetStdHandle(-10);
            if (handle == IntPtr.Zero || handle == new IntPtr(-1))
            {
                return false;
            }

            return GetFileType(handle) == 3; // FILE_TYPE_PIPE
#else
            try
            {
                return Console.IsInputRedirected;
            }
            catch
            {
                return false;
            }
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint GetFileType(IntPtr hFile);
#endif
    }
}
