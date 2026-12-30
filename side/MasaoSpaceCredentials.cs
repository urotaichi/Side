using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace MasaoPlus
{
    internal static class MasaoSpaceCredentials
    {
        internal const string Target = "Side:masao.space";
        private const int Generic = 1;
        private const int NotFound = 1168;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Credential
        {
            public uint Flags;
            public uint Type;
            public string TargetName;
            public string Comment;
            public long LastWritten;
            public uint CredentialBlobSize;
            public IntPtr CredentialBlob;
            public uint Persist;
            public uint AttributeCount;
            public IntPtr Attributes;
            public string TargetAlias;
            public string UserName;
        }

        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

        [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CredWrite(ref Credential credential, uint flags);

        [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CredDelete(string target, int type, int flags);

        [DllImport("advapi32.dll")]
        private static extern void CredFree(IntPtr buffer);

        internal static (string User, string Password)? Read(string target = Target)
        {
            if (!CredRead(target, Generic, 0, out IntPtr pointer))
            {
                int error = Marshal.GetLastWin32Error();
                if (error == NotFound) return null;
                throw new Win32Exception(error);
            }
            try
            {
                Credential credential = Marshal.PtrToStructure<Credential>(pointer);
                if (credential.CredentialBlobSize % 2 != 0 || credential.CredentialBlobSize > 2560 ||
                    credential.CredentialBlob == IntPtr.Zero || string.IsNullOrEmpty(credential.UserName))
                    throw new InvalidOperationException(Localization.Get("MasaoSpace_CredentialInvalid"));
                string password = Marshal.PtrToStringUni(credential.CredentialBlob, (int)credential.CredentialBlobSize / 2);
                if (string.IsNullOrEmpty(password))
                    throw new InvalidOperationException(Localization.Get("MasaoSpace_CredentialInvalid"));
                return (credential.UserName, password);
            }
            finally { CredFree(pointer); }
        }

        internal static void Save(string user, string password, string target = Target)
        {
            Validate(user, password);
            IntPtr blob = Marshal.StringToCoTaskMemUni(password);
            try
            {
                var credential = new Credential
                {
                    Type = Generic,
                    TargetName = target,
                    UserName = user,
                    CredentialBlob = blob,
                    CredentialBlobSize = (uint)(password.Length * 2),
                    Persist = 2
                };
                if (!CredWrite(ref credential, 0)) throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally { Marshal.ZeroFreeCoTaskMemUnicode(blob); }
        }

        internal static void Validate(string user, string password)
        {
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrEmpty(password) || password.Length * 2 > 2560)
                throw new InvalidOperationException(Localization.Get("MasaoSpace_CredentialInvalid"));
        }

        internal static void Delete(string target = Target)
        {
            if (!CredDelete(target, Generic, 0))
            {
                int error = Marshal.GetLastWin32Error();
                if (error != NotFound) throw new Win32Exception(error);
            }
        }
    }
}
