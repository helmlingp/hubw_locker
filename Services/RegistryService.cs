using System;
using System.Diagnostics;
using Microsoft.Win32;
using hubw_locker.Views;

namespace hubw_locker.Services;

public class RegistryService
{
    private const RegistryHive RootHive = RegistryHive.LocalMachine;

    public void SetRegistryKey(string keyName, string value)
    {
        try
        {
            using (var key = RegistryKey.OpenBaseKey(RootHive, RegistryView.Registry64))
            using (var subKey = key.OpenSubKey(OutOfComplianceViewModel.RegKeyPath, writable: true) ?? key.CreateSubKey(OutOfComplianceViewModel.RegKeyPath))
            {
                subKey?.SetValue(keyName, value, RegistryValueKind.String);
                Debug.WriteLine($"Registry key set: {keyName} = {value}");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error setting registry key: {ex.Message}");
        }
    }

    public string? GetRegistryKey(string keyName)
    {
        try
        {
            using (var key = RegistryKey.OpenBaseKey(RootHive, RegistryView.Registry64))
            using (var subKey = key.OpenSubKey(OutOfComplianceViewModel.RegKeyPath))
            {
                var value = subKey?.GetValue(keyName) as string;
                return value;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error reading registry key: {ex.Message}");
            return null;
        }
    }

    public void DeleteRegistryKeyPath()
    {
        try
        {
            using (var key = RegistryKey.OpenBaseKey(RootHive, RegistryView.Registry64))
            {
                key.DeleteSubKeyTree(OutOfComplianceViewModel.RegKeyPath, throwOnMissingSubKey: false);
                Debug.WriteLine($"Registry key deleted: {OutOfComplianceViewModel.RegKeyPath}");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error deleting registry key: {ex.Message}");
        }
    }
}
