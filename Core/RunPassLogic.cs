using System;
using System.Runtime.InteropServices;

namespace RunPass
{
    public class RunPassLogic : IDisposable
    {
        private IntPtr _nativeInstance;

        [DllImport("RunPassLogic.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private static extern IntPtr CreateRunPassLogic(string codiceLicenza, long idverifica);

        [DllImport("RunPassLogic.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void DestroyRunPassLogic(IntPtr instance);

        [DllImport("RunPassLogic.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int LM_GetMese(IntPtr instance);

        [DllImport("RunPassLogic.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int LM_GetAnno(IntPtr instance);

        [DllImport("RunPassLogic.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int LM_CCSI(
            IntPtr instance, int ci, int cl, int ca,
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 5)] int[] cmArr, int cmSize,
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 7)] int[] cuArr, int cuSize
        );

        [DllImport("RunPassLogic.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int LM_TPNMI(
            IntPtr instance,
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)] int[] cmArr, int cmSize,
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 4)] int[] cuArr, int cuSize
        );

        public RunPassLogic(string codiceLicenza, long idverifica)
        {
            _nativeInstance = CreateRunPassLogic(codiceLicenza, idverifica);
        }

        public int EseguiCCS(int ci, int cl, int ca, int[] cm, int[] cu)
        {
            return LM_CCSI(_nativeInstance, ci, cl, ca, cm, cm?.Length ?? 0, cu, cu?.Length ?? 0);
        }

        public int EseguiTPNM(int[] cm, int[] cu)
        {
            return LM_TPNMI(_nativeInstance, cm, cm?.Length ?? 0, cu, cu?.Length ?? 0);
        }

        public int MeseScadenza()
        {
            return LM_GetMese(_nativeInstance);
        }

        public int AnnoScadenza()
        {
            return LM_GetAnno(_nativeInstance);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_nativeInstance != IntPtr.Zero)
            {
                DestroyRunPassLogic(_nativeInstance);
                _nativeInstance = IntPtr.Zero;
            }
        }

        ~RunPassLogic()
        {
            Dispose(false);
        }
    }
}
