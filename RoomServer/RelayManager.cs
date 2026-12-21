using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
class Relay : Form {
 Label status=new Label(),note=new Label();
 Button copy=new Button(); TextBox code=new TextBox();
 Button start=new Button(),stop=new Button(),save=new Button();
 Timer timer=new Timer();
 string file="FacilityTunnel.txt";
 bool Running(){
  try {var p=Process.GetProcessById(int.Parse(File.ReadAllText("relay.pid")));return !p.HasExited && p.ProcessName=="node";} catch{return false;}
 }
 void RefreshState(){
  bool run=Running(), stopping=run && File.Exists("stop.flag");
  bool ready=run && !stopping && File.Exists(file) && File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),file));
  start.Enabled=!run; stop.Enabled=run&&!stopping; copy.Enabled=save.Enabled=ready;
  status.Text=stopping?"종료 중":ready?"●  접속 준비 완료":run?"인터넷 연결 중…":"서버 꺼짐";
  status.ForeColor=ready?Color.PaleGreen:Color.Wheat;
  note.Text=ready?"설정 파일을 다른 PC의 게임 실행 파일 옆에 넣으세요.\n주소가 바뀌면 파일을 다시 저장해 교체하세요.":"창을 닫아도 서버는 실행됩니다. 종료하려면 서버 중지를 누르세요.\n연결이 지연되면 relay-error.log를 확인하세요.";
 }
 void ActionButton(Button b,string label,int x,Action action){
  b.Text=label;b.SetBounds(x,100,158,43);b.BackColor=Color.FromArgb(52,67,78);b.FlatStyle=FlatStyle.Flat;
  b.Click+=delegate{try{action();RefreshState();}catch(Exception ex){MessageBox.Show(ex.Message);}};Controls.Add(b);
 }
 Relay(){
  Text="격리실  |  무료 중계 서버";ClientSize=new Size(566,320);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  BackColor=Color.FromArgb(23,31,39);ForeColor=Color.White;Font=new Font("Malgun Gothic",10);
  status.Font=new Font(Font.FontFamily,17,FontStyle.Bold);status.SetBounds(25,28,510,48);Controls.Add(status);
  note.SetBounds(25,165,530,65);Controls.Add(note);
  ActionButton(start,"서버 시작",25,delegate{
   if(Running())return;
   var info=new ProcessStartInfo("node.exe","supervise.js"){WorkingDirectory=Environment.CurrentDirectory,UseShellExecute=false,CreateNoWindow=true};
   var p=Process.Start(info);File.WriteAllText("relay.pid",p.Id.ToString());
  });
  ActionButton(stop,"서버 중지",203,delegate{File.WriteAllText("stop.flag","stop");});
  ActionButton(save,"설정 파일 저장",381,delegate{using(var d=new SaveFileDialog{FileName=file,Filter="Text|*.txt",RestoreDirectory=true})if(d.ShowDialog()==DialogResult.OK)File.Copy(file,d.FileName,true);});
    var tip=new Label{Text="기존 빌드용 방 번호",AutoSize=true,Left=25,Top=255};Controls.Add(tip);
  code.SetBounds(205,252,145,30);code.MaxLength=6;Controls.Add(code);
  ActionButton(copy,"초대 주소 복사",381,delegate{
   if(!System.Text.RegularExpressions.Regex.IsMatch(code.Text,"^[0-9]{6}$")){MessageBox.Show("방 번호 여섯 자리를 입력하세요.");return;}
   Clipboard.SetText(File.ReadAllText(file).Trim()+"#"+code.Text);
  }); copy.Top=243;
  timer.Interval=1500;timer.Tick+=delegate{RefreshState();};timer.Start();RefreshState();
 }
 [STAThread] static void Main(){Environment.CurrentDirectory=AppDomain.CurrentDomain.BaseDirectory;Application.EnableVisualStyles();Application.Run(new Relay());}
}
