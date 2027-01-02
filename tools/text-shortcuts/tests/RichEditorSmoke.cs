using System;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Windows.Forms;

internal static class RichEditorSmoke
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int count);
    private sealed class Owner : NativeWindow
    {
        internal Owner() { CreateHandle(new CreateParams()); }
    }
    [STAThread]
    private static int Main(string[] args)
    {
        var exit = 1;
        using (var timer = new Timer { Interval = 100 })
        {
            var owner = new Owner();
            timer.Tick += async (sender, eventArgs) =>
            {
                timer.Stop();
                try
                {
                    var target = Native.Target.Current();
                    var title = new StringBuilder(200);
                    GetWindowText(target.Window, title, title.Capacity);
                    if (!title.ToString().Contains("Text Shortcuts Chromium fixture") &&
                        !title.ToString().Contains("Text Shortcuts selection fixture"))
                        throw new Exception("Focus the synthetic WebView fixture first.");
                    await Replace.RunAsync(owner.Handle, target, async (input, cancellation) =>
                    {
                        if (!input.Contains("first synthetic paragraph") || !input.Contains("second synthetic paragraph"))
                            throw new Exception("The whole draft was not captured.");
                        await Task.Delay(150, cancellation);
                        return "Rewritten synthetic draft.";
                    });
                    await Task.Delay(250);
                    using (var client = new WebClient())
                    {
                        var state = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(
                            await client.DownloadStringTaskAsync(args[0] + "/state"));
                        var actual = ((string)state["text"]).TrimEnd('\r', '\n');
                        if (actual != "Rewritten synthetic draft.")
                            throw new Exception("The result was inserted without replacing the draft: " + actual.Replace("\n", " | "));
                    }
                    Console.WriteLine("Rich editor keyboard selection replaced the whole draft without duplicating it.");
                    exit = 0;
                }
                catch (Exception error) { Console.Error.WriteLine(error); }
                finally { Application.ExitThread(); }
            };
            timer.Start();
            Application.Run();
        }
        return exit;
    }
}
