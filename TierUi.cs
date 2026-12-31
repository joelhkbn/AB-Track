using System;
using System.Globalization;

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
    void RefreshDiagnostics() {
        if(diagLabel==null||diagLabel.IsDisposed||tr==null)return;
        string stateKey=tr.State+"|"+tr.Info+"|"+(external??"");
        if(stateKey!=lastLoggedState) {
            lastLoggedState=stateKey;
            AddDebugLog(tr.State+" · "+tr.Info+(external!=""?" · "+external:""));
        }
        if(currentTier=="expert") {
            string diag=tr.State+" · Cocok "+Math.Round(tr.Score*100)+"% · Alt "+Math.Round(tr.AlternateScore*100)+"% · Bagian "+tr.PartsAgreed+"/3 · Box "+(tr.Box.IsEmpty?"-":tr.Box.Width+"×"+tr.Box.Height)+" · View "+tr.View.X.ToString("0.00",Inv)+","+tr.View.Y.ToString("0.00",Inv)+" "+tr.View.Z.ToString("0.00",Inv)+"× · Goal "+tr.Goal.Z.ToString("0.00",Inv)+"×";
            if(diagLabel.Text!=diag)diagLabel.Text=diag;
            string cfg="Tahan "+((double)hold.Value).ToString("0.00",Inv)+" dtk · Kepekaan "+sensitivity.Text+" · Gerak "+MotionRate+" Hz\nDetail "+detail.Text+" · Zoom "+tr.Zoom.ToString("0.00",Inv)+"× · Ukuran "+(tr.KeepSubjectSize?"aktif":"mati")+" (maks "+AutoZoomMaxValue.ToString("0.00",Inv)+"×)";
            if(diagConfig.Text!=cfg)diagConfig.Text=cfg;
        }
        if(sceneInfo!=null) {
            string scene=bind!=null?("Scene "+Binding.Scene+" tetap · Sumber: "+camera.Text+" · tanpa pindah scene"):"Scene CunTrack - Frame tetap · Demo offline · tanpa pindah scene";
            if(sceneInfo.Text!=scene)sceneInfo.Text=scene;
        }
    }
}
}
