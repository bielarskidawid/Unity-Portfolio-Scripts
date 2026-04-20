using UnityEngine;
using System;
using System.Text;

public static class SecurePrefs
{
    private static string GetObfuscationKey()
    {
        return SystemInfo.deviceUniqueIdentifier + "Z1gZ@g_RUSH";
    }

    public static void SetInt(string key, int value)
    {
        string obfuscatedValue = Obfuscate(value.ToString());
        PlayerPrefs.SetString(key, obfuscatedValue);
        PlayerPrefs.Save();
    }

    public static int GetInt(string key, int defaultValue = 0)
    {
        string obfuscatedValue = PlayerPrefs.GetString(key, string.Empty);
        if (string.IsNullOrEmpty(obfuscatedValue)) return defaultValue;

        try
        {
            string deobfuscatedString = Deobfuscate(obfuscatedValue);
            if (int.TryParse(deobfuscatedString, out int result)) return result;
        }
        catch
        {
            Debug.LogWarning(key);
            return defaultValue;
        }
        return defaultValue;
    }

    public static void SetString(string key, string value)
    {
        string obfuscatedValue = Obfuscate(value);
        PlayerPrefs.SetString(key, obfuscatedValue);
        PlayerPrefs.Save();
    }

    public static string GetString(string key, string defaultValue = "")
    {
        string obfuscatedValue = PlayerPrefs.GetString(key, string.Empty);
        if (string.IsNullOrEmpty(obfuscatedValue)) return defaultValue;

        try
        {
            return Deobfuscate(obfuscatedValue);
        }
        catch
        {
            Debug.LogWarning(key);
            return defaultValue;
        }
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    private static string Obfuscate(string data)
    {
        string key = GetObfuscationKey();
        StringBuilder result = new StringBuilder();
        for (int i = 0; i < data.Length; i++)
        {
            result.Append((char)(data[i] ^ key[i % key.Length]));
        }
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(result.ToString()));
    }

    private static string Deobfuscate(string data)
    {
        string key = GetObfuscationKey();
        byte[] decodedBytes = Convert.FromBase64String(data);
        string decodedString = Encoding.UTF8.GetString(decodedBytes);

        StringBuilder result = new StringBuilder();
        for (int i = 0; i < decodedString.Length; i++)
        {
            result.Append((char)(decodedString[i] ^ key[i % key.Length]));
        }
        return result.ToString();
    }
}