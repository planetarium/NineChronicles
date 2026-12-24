using System;
using System.Runtime.InteropServices;

namespace Nekoyume.Helper
{
    /// <summary>
    /// Best-effort hardening of the current process.
    ///
    /// Linux: PR_SET_DUMPABLE=0 makes /proc/&lt;pid&gt;/{maps,mem,environ,...}
    /// owned by root, so another process with the same UID cannot read the
    /// private key from memory. Trade-off: no core dumps and no debugger
    /// attach without root.
    ///
    /// macOS: ptrace(PT_DENY_ATTACH) refuses debugger attach. It may also
    /// block the Unity crash reporter from attaching; that is the trade-off.
    ///
    /// Windows: not implemented here. A DACL deny on the process object can
    /// break Unity, overlays and the crash reporter, and needs hardware
    /// validation; code signing plus a separate user/sandbox is the safer
    /// Windows path.
    /// </summary>
    public static class ProcessSecurity
    {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        private const int PrSetDumpable = 4;

        [DllImport("libc", SetLastError = true)]
        private static extern int prctl(
            int option,
            UIntPtr arg2,
            UIntPtr arg3,
            UIntPtr arg4,
            UIntPtr arg5);
#endif

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private const int PtDenyAttach = 31;

        [DllImport("libc", SetLastError = true)]
        private static extern int ptrace(
            int request,
            IntPtr pid,
            IntPtr addr,
            int data);
#endif

        public static void HardenCurrentProcess()
        {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            try
            {
                var result = prctl(
                    PrSetDumpable,
                    UIntPtr.Zero,
                    UIntPtr.Zero,
                    UIntPtr.Zero,
                    UIntPtr.Zero);
                if (result != 0)
                {
                    NcDebug.LogWarning(
                        "[ProcessSecurity] prctl(PR_SET_DUMPABLE, 0) failed: " +
                        Marshal.GetLastWin32Error());
                }
            }
            catch (Exception e)
            {
                NcDebug.LogWarning(
                    "[ProcessSecurity] prctl(PR_SET_DUMPABLE, 0) failed: " + e.Message);
            }
#endif

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            try
            {
                var result = ptrace(PtDenyAttach, IntPtr.Zero, IntPtr.Zero, 0);
                if (result != 0)
                {
                    NcDebug.LogWarning(
                        "[ProcessSecurity] ptrace(PT_DENY_ATTACH) failed: " +
                        Marshal.GetLastWin32Error());
                }
            }
            catch (Exception e)
            {
                NcDebug.LogWarning(
                    "[ProcessSecurity] ptrace(PT_DENY_ATTACH) failed: " + e.Message);
            }
#endif
        }
    }
}
