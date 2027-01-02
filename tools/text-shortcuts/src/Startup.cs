using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

internal static class Startup
{
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "WindowsTextShortcuts";
    private const int FileNotFound = unchecked((int)0x80070002);
    private const int TaskCreate = 2;
    private const int InteractiveToken = 3;
    private const int LogonTrigger = 9;
    private const int ExecuteAction = 0;
    private const int IgnoreNewInstance = 2;

    private static readonly string UserId = GetUserId();
    private static readonly string TaskName = "Text Shortcuts - " + UserId;

    private static string ShortcutPath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Text Shortcuts.lnk"); }
    }

    private static bool IsLegacyEntry(RegistryKey run)
    {
        return run != null && String.Equals(run.GetValue(RunName) as string,
            Auth.Quote(Auth.ApplicationPath), StringComparison.OrdinalIgnoreCase);
    }

    internal static void Migrate()
    {
        using (var run = Registry.CurrentUser.OpenSubKey(RunPath))
            if (!HasLegacyShortcut() && !IsLegacyEntry(run)) return;

        var service = ConnectScheduler();
        dynamic folder = service.GetFolder(@"\");
        if (GetOwnTask(folder) == null) CreateTask(service, folder);
        RemoveLegacyEntries();
    }

    internal static bool IsEnabled()
    {
        var task = GetOwnTask(ConnectScheduler().GetFolder(@"\"));
        if (task != null) return task.Enabled;
        using (var run = Registry.CurrentUser.OpenSubKey(RunPath))
            return HasLegacyShortcut() || IsLegacyEntry(run);
    }

    internal static void SetEnabled(bool enabled)
    {
        var service = ConnectScheduler();
        dynamic folder = service.GetFolder(@"\");
        var task = GetOwnTask(folder);
        if (enabled)
        {
            if (task == null) CreateTask(service, folder);
            else task.Enabled = true;
        }
        RemoveLegacyEntries();
        if (!enabled && task != null) folder.DeleteTask(TaskName, 0);
    }

    private static string GetUserId()
    {
        using (var identity = WindowsIdentity.GetCurrent())
            return identity.User.Value;
    }

    private static dynamic ConnectScheduler()
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        service.Connect();
        return service;
    }

    private static dynamic GetOwnTask(dynamic folder)
    {
        dynamic task;
        try { task = folder.GetTask(TaskName); }
        catch (FileNotFoundException) { return null; }
        catch (COMException error)
        {
            if (error.ErrorCode != FileNotFound) throw;
            return null;
        }

        dynamic actions = task.Definition.Actions;
        if (actions.Count == 1)
        {
            dynamic action = actions.Item(1);
            if (action.Type == ExecuteAction &&
                String.Equals((string)action.Path, Auth.ApplicationPath, StringComparison.OrdinalIgnoreCase) &&
                String.IsNullOrEmpty((string)action.Arguments))
                return task;
        }
        throw new IOException("This user's Text Shortcuts startup task points to a different executable.");
    }

    private static void CreateTask(dynamic service, dynamic folder)
    {
        dynamic definition = service.NewTask(0);
        definition.RegistrationInfo.Description = "Starts Text Shortcuts when you sign in to Windows.";
        definition.Principal.UserId = UserId;
        definition.Principal.LogonType = InteractiveToken;

        dynamic trigger = definition.Triggers.Create(LogonTrigger);
        trigger.UserId = UserId;
        trigger.Delay = "PT10S";

        definition.Settings.DisallowStartIfOnBatteries = false;
        definition.Settings.StopIfGoingOnBatteries = false;
        definition.Settings.ExecutionTimeLimit = "PT0S";
        definition.Settings.MultipleInstances = IgnoreNewInstance;

        dynamic action = definition.Actions.Create(ExecuteAction);
        action.Path = Auth.ApplicationPath;
        action.WorkingDirectory = Path.GetDirectoryName(Auth.ApplicationPath);

        dynamic task = folder.RegisterTaskDefinition(TaskName, definition, TaskCreate, UserId, null, InteractiveToken, null);
        if (!task.Enabled) throw new IOException("Windows did not enable the startup task.");
    }

    private static void RemoveLegacyEntries()
    {
        if (HasLegacyShortcut()) File.Delete(ShortcutPath);
        using (var run = Registry.CurrentUser.OpenSubKey(RunPath, true))
        {
            if (IsLegacyEntry(run)) run.DeleteValue(RunName, false);
        }
    }

    private static bool HasLegacyShortcut()
    {
        if (!File.Exists(ShortcutPath)) return false;
        var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        try
        {
            var shortcut = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                new object[] { ShortcutPath });
            try
            {
                return String.Equals(GetProperty(shortcut, "TargetPath"), Auth.ApplicationPath, StringComparison.OrdinalIgnoreCase)
                    && String.IsNullOrEmpty(GetProperty(shortcut, "Arguments"));
            }
            finally { Marshal.FinalReleaseComObject(shortcut); }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }

    private static string GetProperty(object shortcut, string property)
    {
        return shortcut.GetType().InvokeMember(property, BindingFlags.GetProperty, null, shortcut, null) as string;
    }
}
