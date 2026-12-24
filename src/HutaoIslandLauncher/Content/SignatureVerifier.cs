// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace HutaoIslandLauncher.Content;

/// <summary>
/// Accepts only files signed by the project's own root certificate. The content directory is
/// writable by the user while its files run elevated, so their origin is checked on every launch.
/// </summary>
internal static unsafe class SignatureVerifier
{
    private const int CERT_E_UNTRUSTEDROOT = unchecked((int)0x800B0109);

    private static readonly Lazy<X509Certificate2> Root = new(LoadRoot);

    public static bool IsTrusted(FileStream file)
    {
        // Released files can carry an older self-signed signature next to the one issued by the root.
        uint secondaryCount = 0;
        for (uint index = 0; index <= secondaryCount; index++)
        {
            if (IsSignatureTrusted(file, index, ref secondaryCount))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSignatureTrusted(FileStream file, uint index, ref uint secondaryCount)
    {
        fixed (char* path = file.Name)
        {
            WINTRUST_FILE_INFO fileInfo = new()
            {
                cbStruct = (uint)sizeof(WINTRUST_FILE_INFO),
                pcwszFilePath = path,
                hFile = file.SafeFileHandle.DangerousGetHandle(),
            };

            WINTRUST_SIGNATURE_SETTINGS settings = new()
            {
                cbStruct = (uint)sizeof(WINTRUST_SIGNATURE_SETTINGS),
                dwIndex = index,
                dwFlags = 1 | 2, // WSS_VERIFY_SPECIFIC | WSS_GET_SECONDARY_SIG_COUNT
            };

            WINTRUST_DATA data = new()
            {
                cbStruct = (uint)sizeof(WINTRUST_DATA),
                dwUIChoice = 2, // WTD_UI_NONE
                dwUnionChoice = 1, // WTD_CHOICE_FILE
                pFile = &fileInfo,
                dwStateAction = 1, // WTD_STATEACTION_VERIFY
                dwProvFlags = 0x1000, // WTD_CACHE_ONLY_URL_RETRIEVAL
                pSignatureSettings = &settings,
            };

            Guid action = new("00AAC56B-CD44-11D0-8CC2-00C04FC295EE"); // WINTRUST_ACTION_GENERIC_VERIFY_V2
            int result = WinVerifyTrust(-1, &action, &data);
            try
            {
                secondaryCount = Math.Max(secondaryCount, settings.cSecondarySigs);

                // Windows checks that the content matches the signature. The project root is usually
                // not installed on the machine; that outcome is expected, and the chain is pinned here.
                return result is 0 or CERT_E_UNTRUSTEDROOT && IsIssuedByRoot(data.hWVTStateData);
            }
            finally
            {
                data.dwStateAction = 2; // WTD_STATEACTION_CLOSE
                _ = WinVerifyTrust(-1, &action, &data);
            }
        }
    }

    // The signer has to come from the verification state: reading the file again may select the
    // certificate of a different signature than the one whose digest was just checked.
    private static bool IsIssuedByRoot(nint state)
    {
        nint provider = WTHelperProvDataFromStateData(state);
        CRYPT_PROVIDER_SGNR* signer = provider is 0 ? null : WTHelperGetProvSignerFromChain(provider, 0, 0, 0);
        if (signer is null || signer->csCertChain is 0)
        {
            return false;
        }

        using X509Certificate2 certificate = new(signer->pasCertChain->pCert);
        using X509Chain chain = new();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(Root.Value);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return chain.Build(certificate);
    }

    private static X509Certificate2 LoadRoot()
    {
        using Stream stream = typeof(SignatureVerifier).Assembly.GetManifestResourceStream("RootCA.cer")!;
        byte[] data = new byte[stream.Length];
        stream.ReadExactly(data);
        return X509CertificateLoader.LoadCertificate(data);
    }

    [DllImport("wintrust.dll", ExactSpelling = true)]
    private static extern int WinVerifyTrust(nint hwnd, Guid* pgActionID, WINTRUST_DATA* pWVTData);

    [DllImport("wintrust.dll", ExactSpelling = true)]
    private static extern nint WTHelperProvDataFromStateData(nint hStateData);

    [DllImport("wintrust.dll", ExactSpelling = true)]
    private static extern CRYPT_PROVIDER_SGNR* WTHelperGetProvSignerFromChain(nint pProvData, uint idxSigner, int fCounterSigner, uint idxCounterSigner);

#pragma warning disable CS0649 // Assigned by Windows
    private struct WINTRUST_FILE_INFO
    {
        public uint cbStruct;
        public char* pcwszFilePath;
        public nint hFile;
        public Guid* pgKnownSubject;
    }

    private struct WINTRUST_SIGNATURE_SETTINGS
    {
        public uint cbStruct;
        public uint dwIndex;
        public uint dwFlags;
        public uint cSecondarySigs;
        public uint dwVerifiedSigIndex;
        public void* pCryptoPolicy;
    }

    private struct WINTRUST_DATA
    {
        public uint cbStruct;
        public void* pPolicyCallbackData;
        public void* pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public WINTRUST_FILE_INFO* pFile;
        public uint dwStateAction;
        public nint hWVTStateData;
        public char* pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public WINTRUST_SIGNATURE_SETTINGS* pSignatureSettings;
    }

    // Leading members only
    private struct CRYPT_PROVIDER_SGNR
    {
        public uint cbStruct;
        public uint sftVerifyAsOfLow;
        public uint sftVerifyAsOfHigh;
        public uint csCertChain;
        public CRYPT_PROVIDER_CERT* pasCertChain;
    }

    // Leading members only
    private struct CRYPT_PROVIDER_CERT
    {
        public uint cbStruct;
        public nint pCert;
    }
#pragma warning restore CS0649
}
