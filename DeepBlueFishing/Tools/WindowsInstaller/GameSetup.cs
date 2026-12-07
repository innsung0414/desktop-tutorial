using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;

class Setup : Form {
    readonly TextBox folder = new TextBox();
    readonly Button browse = new Button();
    readonly Button install = new Button();
    readonly Label status = new Label();
    bool busy;
    public Setup() {
        Text = "Deep Blue 설치";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Malgun Gothic", 10);
        ClientSize = new Size(560, 214);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        var title = new Label { Text="Deep Blue 설치", Font=new Font(Font, FontStyle.Bold), AutoSize=true, Left=72, Top=25 };
        Controls.Add(new PictureBox { Image=Icon.ToBitmap(), SizeMode=PictureBoxSizeMode.Zoom, Left=20, Top=15, Width=42, Height=42 });
        Controls.Add(title);
        Controls.Add(new Label {Text="설치할 폴더", AutoSize=true, Left=20, Top=70});
        folder.SetBounds(20, 97, 411, 30);
        folder.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Deep Blue");
        browse.Text="경로 변경";
        browse.SetBounds(440,95,100,32);
        browse.Click += delegate {
            using(var d=new FolderBrowserDialog { Description="Deep Blue를 설치할 폴더를 선택하세요.", SelectedPath=folder.Text })
                if(d.ShowDialog(this)==DialogResult.OK) folder.Text=d.SelectedPath;
        };
        install.Text="설치";
        install.SetBounds(440,157,100,36);
        install.Click += async delegate { await InstallGame(); };
        status.SetBounds(20,154,400,55);
        Controls.AddRange(new Control[] {folder,browse,install,status});
        FormClosing += delegate(object sender, FormClosingEventArgs e) { if(busy)e.Cancel=true; };
    }
    async Task InstallGame() {
        string temp=Path.Combine(Path.GetTempPath(),"DeepBlue-"+Guid.NewGuid().ToString("N")+".msi");
        try {
            string path=folder.Text.Trim();
            if(!Path.IsPathRooted(path) || path.IndexOf('"')>=0) throw new IOException("전체 폴더 경로를 입력하세요.");
            path=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
            if(path.Length<4) throw new IOException("게임 전용 폴더를 선택하세요.");
            busy=true;
            install.Enabled=browse.Enabled=folder.Enabled=false;
            status.Text="게임 파일을 설치하고 있습니다…";
            int result=await Task.Run(delegate {
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("DeepBlue.msi"))
                using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write)) stream.CopyTo(file);
                string args="/i \""+temp+"\" INSTALLDIR=\""+path+"\" /qn /norestart";
                using(var proc=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),args) {UseShellExecute=false})) {
                    proc.WaitForExit(); return proc.ExitCode;
                }
            });
            if(result!=0 && result!=3010) throw new IOException("Windows Installer 오류 "+result);
            if(!File.Exists(Path.Combine(path,"Deep Blue.exe"))) throw new IOException("기존 설치 위치를 확인하세요. 위치를 옮기려면 먼저 기존 설치를 제거하세요.");
            MessageBox.Show(this,"설치가 완료되었습니다.\n"+path,Text);
            busy=false; Close();
        } catch(Exception ex) { status.Text=ex.Message; }
        finally { busy=false; install.Enabled=browse.Enabled=folder.Enabled=true; try { File.Delete(temp); } catch(IOException) {} }
    }
    [STAThread] static void Main() { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Setup()); }
}
