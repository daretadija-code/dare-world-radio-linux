// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DareWorldRadio.Services;

/// <summary>
/// Cross-platform / Linux-hardened secret encryption for OAuth/sync/admin tokens.
/// Uses AES-256-GCM authenticated encryption with a machine- and user-bound PBKDF2 key
/// plus owner-only POSIX 0600 file permissions (replacing Windows DPAPI cleanly on Linux).
/// </summary>
public static class LinuxSecretStore
{
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int Pbkdf2Iterations = 120_000;
    private static readonly byte[] FormatMagic = "DWRS1"u8.ToArray();

    public static byte[] ProtectBytes(byte[] plaintext, string purpose = "dare-world-radio-secret")
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = DeriveMachineUserKey(salt, purpose);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Encrypt(nonce, plaintext, ciphertext, tag, Encoding.UTF8.GetBytes(purpose));
        }

        CryptographicOperations.ZeroMemory(key);

        using var ms = new MemoryStream(FormatMagic.Length + SaltSize + NonceSize + TagSize + ciphertext.Length);
        ms.Write(FormatMagic);
        ms.Write(salt);
        ms.Write(nonce);
        ms.Write(tag);
        ms.Write(ciphertext);
        return ms.ToArray();
    }

    public static byte[] UnprotectBytes(byte[] blob, string purpose = "dare-world-radio-secret")
    {
        ArgumentNullException.ThrowIfNull(blob);

        var headerLen = FormatMagic.Length + SaltSize + NonceSize + TagSize;
        if (blob.Length < headerLen)
            throw new CryptographicException("Encrypted secret payload is too short.");

        for (var i = 0; i < FormatMagic.Length; i++)
        {
            if (blob[i] != FormatMagic[i])
                throw new CryptographicException("Unsupported secret payload format.");
        }

        var offset = FormatMagic.Length;
        var salt = blob.AsSpan(offset, SaltSize).ToArray();
        offset += SaltSize;
        var nonce = blob.AsSpan(offset, NonceSize);
        offset += NonceSize;
        var tag = blob.AsSpan(offset, TagSize);
        offset += TagSize;
        var ciphertext = blob.AsSpan(offset);

        var key = DeriveMachineUserKey(salt, purpose);
        var plaintext = new byte[ciphertext.Length];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, plaintext, Encoding.UTF8.GetBytes(purpose));
            return plaintext;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public static void WriteProtectedFile(string filePath, byte[] plaintext, string purpose)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var encrypted = ProtectBytes(plaintext, purpose);
        var tempPath = filePath + ".tmp";
        File.WriteAllBytes(tempPath, encrypted);
        ApplyOwnerOnlyPermissions(tempPath);
        File.Move(tempPath, filePath, overwrite: true);
        ApplyOwnerOnlyPermissions(filePath);
    }

    public static byte[]? ReadProtectedFile(string filePath, string purpose)
    {
        if (!File.Exists(filePath)) return null;
        var blob = File.ReadAllBytes(filePath);
        return UnprotectBytes(blob, purpose);
    }

    public static void ApplyOwnerOnlyPermissions(string filePath)
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsFreeBSD() || OperatingSystem.IsMacOS())
        {
            try
            {
                File.SetUnixFileMode(filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
            catch
            {
                // Best-effort on filesystems without POSIX mode support (e.g. FAT/NTFS mounts)
            }
        }
    }

    private static byte[] DeriveMachineUserKey(byte[] salt, string purpose)
    {
        var machineEntropy = ReadLinuxMachineId() ?? Environment.MachineName;
        var userEntropy = Environment.UserName + "|" + Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var material = Encoding.UTF8.GetBytes($"{machineEntropy}|{userEntropy}|{purpose}|DareWorldRadioLinux465");
        return Rfc2898DeriveBytes.Pbkdf2(material, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeySize);
    }

    private static string? ReadLinuxMachineId()
    {
        try
        {
            foreach (var p in new[] { "/etc/machine-id", "/var/lib/dbus/machine-id" })
            {
                if (File.Exists(p))
                {
                    var text = File.ReadAllText(p).Trim();
                    if (!string.IsNullOrWhiteSpace(text)) return text;
                }
            }
        }
        catch
        {
            // Fallback to machine name
        }
        return null;
    }
}
