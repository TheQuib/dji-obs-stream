using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public class RTMPServerLauncher : Form
{
    private readonly string baseDirectory;
    private readonly string nginxExe;
    private readonly Label status;
    private readonly Panel statusPanel;
    private readonly Label httpStatus;
    private readonly Label rtmpStatus;
    private readonly TextBox streamAddress;
    private readonly Button startButton;
    private readonly Button stopButton;
    private readonly System.Windows.Forms.Timer statusTimer;
    private readonly Button copyButton;

    public RTMPServerLauncher()
    {
        baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
        nginxExe = Path.Combine(baseDirectory, "nginx.exe");

        Text = "DJI / OBS Stream Server";
        Width = 600;
        Height = 470;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        BackColor = Color.FromArgb(226, 230, 235);
        Padding = new Padding(1);
        Font = new Font("Segoe UI", 9);

        Panel header = new Panel
        {
            BackColor = Color.White,
            Location = new Point(1, 1),
            Size = new Size(598, 70)
        };

        Label title = new Label
        {
            Text = "DJI / OBS",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = Color.FromArgb(32, 40, 49),
            Location = new Point(26, 18),
            Size = new Size(220, 34)
        };

        Label subtitle = new Label
        {
            Text = "STREAM SERVER",
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            ForeColor = Color.FromArgb(135, 145, 156),
            Location = new Point(252, 29),
            Size = new Size(150, 18)
        };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);

        Button closeButton = new Button
        {
            Text = "×",
            Font = new Font("Segoe UI", 16),
            ForeColor = Color.FromArgb(100, 110, 120),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            Location = new Point(550, 0),
            Size = new Size(48, 42),
            Cursor = Cursors.Hand,
            TabStop = false
        };
        closeButton.FlatAppearance.BorderSize = 0;
        closeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(249, 232, 232);
        closeButton.Click += (sender, args) => Close();

        Button minimizeButton = new Button
        {
            Text = "–",
            Font = new Font("Segoe UI", 14),
            ForeColor = Color.FromArgb(100, 110, 120),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            Location = new Point(506, 0),
            Size = new Size(44, 42),
            Cursor = Cursors.Hand,
            TabStop = false
        };
        minimizeButton.FlatAppearance.BorderSize = 0;
        minimizeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(239, 242, 245);
        minimizeButton.Click += (sender, args) => WindowState = FormWindowState.Minimized;
        header.Controls.Add(closeButton);
        header.Controls.Add(minimizeButton);
        header.MouseDown += DragWindow;
        title.MouseDown += DragWindow;
        subtitle.MouseDown += DragWindow;

        Label addressHeading = new Label
        {
            Text = "STREAM ADDRESS",
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            ForeColor = Color.FromArgb(119, 130, 142),
            Location = new Point(28, 96),
            Size = new Size(200, 18)
        };

        Label addressTitle = new Label
        {
            Text = "Your RTMP endpoint",
            Font = new Font("Segoe UI", 19, FontStyle.Bold),
            ForeColor = Color.FromArgb(32, 40, 49),
            Location = new Point(26, 119),
            Size = new Size(410, 34)
        };

        Label addressNote = new Label
        {
            Text = "Use this address in DJI and OBS. Both devices must be on the same network.",
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.FromArgb(112, 122, 133),
            Location = new Point(28, 158),
            Size = new Size(535, 22)
        };

        string ipAddress = GetLanIpAddress();
        streamAddress = new TextBox
        {
            Text = "rtmp://" + ipAddress + ":1935/live",
            Font = new Font("Consolas", 12),
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(36, 48, 61),
            Location = new Point(18, 30),
            Size = new Size(390, 26),
            TabStop = false
        };

        Panel addressPanel = new Panel
        {
            BackColor = Color.White,
            Location = new Point(24, 190),
            Size = new Size(552, 86)
        };
        addressPanel.Controls.Add(streamAddress);
        addressPanel.Paint += (sender, args) =>
        {
            using (Pen border = new Pen(Color.FromArgb(226, 230, 235)))
                args.Graphics.DrawRectangle(border, 0, 0, addressPanel.Width - 1, addressPanel.Height - 1);
        };

        copyButton = new Button
        {
            Text = "Copy address",
            Font = new Font("Segoe UI", 9),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(241, 244, 247),
            ForeColor = Color.FromArgb(48, 64, 81),
            Location = new Point(430, 24),
            Size = new Size(104, 38),
            Cursor = Cursors.Hand
        };
        copyButton.FlatAppearance.BorderSize = 0;
        copyButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(229, 235, 241);
        copyButton.Click += (sender, args) =>
        {
            Clipboard.SetText(streamAddress.Text);
            copyButton.Text = "Copied";
        };
        addressPanel.Controls.Add(copyButton);

        Label serverHeading = new Label
        {
            Text = "SERVER",
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            ForeColor = Color.FromArgb(119, 130, 142),
            Location = new Point(28, 301),
            Size = new Size(160, 18)
        };

        status = new Label
        {
            Text = "Checking server...",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = Color.FromArgb(42, 52, 62),
            Location = new Point(18, 13),
            Size = new Size(260, 26)
        };

        httpStatus = new Label
        {
            Text = "HTTP 80  ·  checking",
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.FromArgb(112, 122, 133),
            Location = new Point(18, 47),
            Size = new Size(225, 20)
        };

        rtmpStatus = new Label
        {
            Text = "RTMP 1935  ·  checking",
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.FromArgb(112, 122, 133),
            Location = new Point(275, 47),
            Size = new Size(245, 20)
        };

        statusPanel = new Panel
        {
            BackColor = Color.White,
            Location = new Point(24, 324),
            Size = new Size(552, 78)
        };
        statusPanel.Controls.Add(status);
        statusPanel.Controls.Add(httpStatus);
        statusPanel.Controls.Add(rtmpStatus);
        statusPanel.Paint += (sender, args) =>
        {
            using (Pen border = new Pen(Color.FromArgb(226, 230, 235)))
                args.Graphics.DrawRectangle(border, 0, 0, statusPanel.Width - 1, statusPanel.Height - 1);
        };

        startButton = new Button
        {
            Text = "Start server",
            Location = new Point(24, 419),
            Size = new Size(266, 42),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(38, 112, 82),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        startButton.FlatAppearance.BorderSize = 0;
        startButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(32, 96, 70);
        startButton.Click += (sender, args) => StartServer();

        stopButton = new Button
        {
            Text = "Stop server",
            Location = new Point(310, 419),
            Size = new Size(266, 42),
            Font = new Font("Segoe UI", 10),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(70, 80, 90),
            Cursor = Cursors.Hand
        };
        stopButton.FlatAppearance.BorderColor = Color.FromArgb(215, 220, 226);
        stopButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(244, 246, 248);
        stopButton.Click += (sender, args) => StopServer();

        Controls.Add(header);
        Controls.Add(addressHeading);
        Controls.Add(addressTitle);
        Controls.Add(addressNote);
        Controls.Add(addressPanel);
        Controls.Add(serverHeading);
        Controls.Add(statusPanel);
        Controls.Add(startButton);
        Controls.Add(stopButton);

        Shown += (sender, args) => RefreshStatus();

        statusTimer = new System.Windows.Forms.Timer { Interval = 3000 };
        statusTimer.Tick += (sender, args) => RefreshStatus();
        statusTimer.Start();
    }

    private void DragWindow(object sender, MouseEventArgs args)
    {
        if (args.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

    private string GetLanIpAddress()
    {
        try
        {
            IPAddress[] addresses = NetworkInterface.GetAllNetworkInterfaces()
                .Where(adapter =>
                    adapter.OperationalStatus == OperationalStatus.Up &&
                    adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    adapter.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
                .Select(address => address.Address)
                .Where(address =>
                    address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.IsLoopback(address) &&
                    !address.ToString().StartsWith("169.254.", StringComparison.Ordinal))
                .ToArray();

            IPAddress wifiAddress = addresses.FirstOrDefault(address =>
            {
                string value = address.ToString();
                return value.StartsWith("192.168.", StringComparison.Ordinal);
            });

            if (wifiAddress != null)
                return wifiAddress.ToString();

            IPAddress lanAddress = addresses.FirstOrDefault(address =>
            {
                string value = address.ToString();
                return value.StartsWith("10.", StringComparison.Ordinal) ||
                       value.StartsWith("172.", StringComparison.Ordinal);
            });

            if (lanAddress != null)
                return lanAddress.ToString();

            if (addresses.Length > 0)
                return addresses[0].ToString();
        }
        catch
        {
        }

        return "<PC-IP>";
    }

    private bool HasLocalNginx()
    {
        try
        {
            string expected = Path.GetFullPath(nginxExe);
            return Process.GetProcessesByName("nginx").Any(process =>
            {
                try
                {
                    return string.Equals(
                        Path.GetFullPath(process.MainModule.FileName),
                        expected,
                        StringComparison.OrdinalIgnoreCase);
                }
                catch
                {
                    return false;
                }
            });
        }
        catch
        {
            return false;
        }
    }

    private bool PortIsOpen(int port)
    {
        try
        {
            using (TcpClient client = new TcpClient())
            {
                IAsyncResult result = client.BeginConnect("127.0.0.1", port, null, null);
                bool success = result.AsyncWaitHandle.WaitOne(300);
                if (!success)
                    return false;
                client.EndConnect(result);
                return true;
            }
        }
        catch
        {
            return false;
        }
    }

    private void RefreshStatus()
    {
        bool running = HasLocalNginx();
        bool http = PortIsOpen(80);
        bool rtmp = PortIsOpen(1935);

        startButton.Enabled = !running;
        stopButton.Enabled = running;
        status.Text = running ? "Server is running" : "Server is stopped";
        status.ForeColor = running
            ? Color.FromArgb(39, 119, 83)
            : Color.FromArgb(75, 84, 94);
        statusPanel.BackColor = running
            ? Color.FromArgb(237, 247, 241)
            : Color.FromArgb(240, 243, 246);
        httpStatus.Text = "HTTP 80  ·  " + (http ? "ready" : "not reachable");
        rtmpStatus.Text = "RTMP 1935  ·  " + (rtmp ? "ready" : "not reachable");
        httpStatus.ForeColor = http
            ? Color.FromArgb(39, 119, 83)
            : Color.FromArgb(105, 117, 130);
        rtmpStatus.ForeColor = rtmp
            ? Color.FromArgb(39, 119, 83)
            : Color.FromArgb(105, 117, 130);
    }

    private void StartServer()
    {
        if (!File.Exists(nginxExe))
        {
            MessageBox.Show("nginx.exe could not be found.", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (HasLocalNginx())
        {
            RefreshStatus();
            return;
        }

        ProcessStartInfo start = new ProcessStartInfo
        {
            FileName = nginxExe,
            WorkingDirectory = baseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            Process server = Process.Start(start);
            if (server == null)
            {
                MessageBox.Show("Nginx could not be started.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            System.Threading.Thread.Sleep(800);
            RefreshStatus();

            if (!HasLocalNginx() || (!PortIsOpen(80) && !PortIsOpen(1935)))
            {
                status.Text = "Could not start. Check logs\\error.log.";
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Start error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StopServer()
    {
        try
        {
            ProcessStartInfo stop = new ProcessStartInfo
            {
                FileName = nginxExe,
                Arguments = "-s stop",
                WorkingDirectory = baseDirectory,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process process = Process.Start(stop);
            if (process != null)
                process.WaitForExit(3000);

            System.Threading.Thread.Sleep(300);
            RefreshStatus();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Stop error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new RTMPServerLauncher());
    }
}
