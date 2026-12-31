using System;
using System.Globalization;
using System.Drawing;

namespace CunTrack {
public sealed partial class AppForm {
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    void AddDebugLog(string text) {
        if(String.IsNullOrEmpty(text))return;
        debugLines.Add(DateTime.Now.ToString("HH:mm:ss.fff",Inv)+" "+text);
        if(debugLines.Count>160)debugLines.RemoveRange(0,debugLines.Count-160);
        if(debugLog!=null&&!debugLog.IsDisposed) {
            try {
                debugLog.Text=String.Join("\r\n",debugLines.ToArray());
                debugLog.SelectionStart=debugLog.TextLength;
                debugLog.ScrollToCaret();
            } catch {}
        }
    }
    void UpdateTuningLabels() {
        if(tr==null)return;
        if(sensitivityValue!=null&&!sensitivityValue.IsDisposed) {
            string s=tr.Sensitivity==0?"Ketat 62+":tr.Sensitivity==2?"Toleran 50+":"Seimbang 55+";
            if(sensitivityValue.Text!=s){sensitivityValue.Text=s;sensitivityValue.Invalidate();}
        }
        if(motionValue!=null&&!motionValue.IsDisposed) {
            string m=MotionRate+" Hz";
            if(motionValue.Text!=m){motionValue.Text=m;motionValue.Invalidate();}
        }
        if(zoomText!=null&&!zoomText.IsDisposed&&tr!=null) {
            string z=tr.Zoom.ToString("0.00",Inv)+"×";
            if(zoomText.Text!=z){zoomText.Text=z;zoomText.Invalidate();}
        }
    }
    void RefreshDiagnostics() {
        if(tr==null||diagCocok==null||diagCocok.IsDisposed)return;
        string stateKey=tr.State+"|"+tr.Info+"|"+(external??"");
        if(stateKey!=lastLoggedState) {
            lastLoggedState=stateKey;
            AddDebugLog(tr.State+" · "+tr.Info+(external!=""?" · "+external:""));
        }
        UpdateTuningLabels();
        if(diagLive!=null&&!diagLive.IsDisposed) {
            string st=tr.State;
            if(diagLive.Text!=st){diagLive.Text=st;diagLive.Invalidate();}
            Color back,fore,dot;
            if(st=="TRACKING"){back=Theme.GreenSoft;fore=Theme.Green;dot=Theme.Dark?Color.FromArgb(84,224,170):Color.FromArgb(31,167,116);}
            else if(st=="HOLD"||st=="DEGRADED"){back=Theme.AmberSoft;fore=Theme.Amber;dot=Theme.Dark?Color.FromArgb(255,196,90):Color.FromArgb(216,146,44);}
            else if(st=="LOST"){back=Theme.DangerSoft;fore=Theme.Danger;dot=Theme.Dark?Color.FromArgb(255,116,138):Color.FromArgb(205,62,82);}
            else {back=Theme.NeutralSoft;fore=Theme.Slate;dot=Theme.Muted;}
            diagLive.BadgeBack=back;diagLive.BadgeFore=fore;diagLive.BadgeDotColor=dot;
        }
        string cocok=Math.Round(tr.Score*100)+"%";
        string alt=Math.Round(tr.AlternateScore*100)+"%";
        string bagian=tr.PartsAgreed+" / 3";
        string box=tr.Box.IsEmpty?"-":tr.Box.Width+" × "+tr.Box.Height;
        string view,goal;
        if(shell!=null&&shell.ClientSize.Width<900) {
            view=tr.View.X.ToString("0.00",Inv)+","+tr.View.Y.ToString("0.00",Inv)+" "+tr.View.Z.ToString("0.00",Inv)+"×";
        } else {
            view=tr.View.X.ToString("0.00",Inv)+", "+tr.View.Y.ToString("0.00",Inv)+" · "+tr.View.Z.ToString("0.00",Inv)+"×";
        }
        goal=tr.Goal.Z.ToString("0.00",Inv)+"×";
        if(diagCocok.Text!=cocok)diagCocok.Text=cocok;
        if(diagAlt.Text!=alt)diagAlt.Text=alt;
        if(diagState.Text!=tr.State)diagState.Text=tr.State;
        if(diagBagian.Text!=bagian)diagBagian.Text=bagian;
        if(diagBox.Text!=box)diagBox.Text=box;
        if(diagView.Text!=view)diagView.Text=view;
        if(diagGoal.Text!=goal)diagGoal.Text=goal;
    }
}
}
