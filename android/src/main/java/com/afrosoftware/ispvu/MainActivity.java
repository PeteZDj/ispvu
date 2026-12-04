package com.afrosoftware.ispvu;

import android.content.Intent;
import android.os.Bundle;
import android.os.SystemClock;
import android.widget.*;
import org.json.*;
import java.io.*;
import java.net.*;
import java.security.SecureRandom;
import java.text.DateFormat;
import java.util.*;
import java.util.concurrent.*;

public class MainActivity extends Screen {
    static final String BASE="https://ispvu.afrosoftware.com/api/v1/speed/";
    final ExecutorService worker=Executors.newSingleThreadExecutor();
    TextView phase,latest;LinearLayout previous;Button start,share;
    String report;
    @Override public void onCreate(Bundle state){
        super.onCreate(state);setup();LinearLayout paper=page();
        label(paper,"ISPvu",32,true);label(paper,"Connection test",23,true);
        label(paper,"Measure your phone’s connection to the ISPvu server. One test transfers about 9 MB.",16,false);
        phase=label(paper,"Ready to test",16,false);latest=label(paper,"",21,true);
        start=action(paper,"Run connection test",this::run);
        share=action(paper,"Share result",()->startActivity(Intent.createChooser(new Intent(Intent.ACTION_SEND)
            .setType("text/plain").putExtra(Intent.EXTRA_TEXT,report),"Share ISPvu result")));
        label(paper,"Recent measurements",21,true);previous=new LinearLayout(this);previous.setOrientation(1);paper.addView(previous);render();
    }
    JSONArray history(){try{return new JSONArray(getPreferences(0).getString("history","[]"));}catch(JSONException e){return new JSONArray();}}
    String format(JSONObject r){return String.format(Locale.getDefault(),"↓ %.1f Mbps    ↑ %.1f Mbps\nLatency %.0f ms    Jitter %.0f ms",
        r.optDouble("down"),r.optDouble("up"),r.optDouble("latency"),r.optDouble("jitter"));}
    void render(){
        JSONArray rows=history();previous.removeAllViews();share.setEnabled(rows.length()>0);
        if(rows.length()==0){label(previous,"Your measurements will appear here.",15,false);return;}
        JSONObject first=rows.optJSONObject(0);latest.setText(format(first));report="ISPvu · "+DateFormat.getDateTimeInstance().format(new Date(first.optLong("at")))+"\n"+format(first);
        for(int i=0;i<rows.length();i++){JSONObject item=rows.optJSONObject(i);label(previous,DateFormat.getDateTimeInstance().format(new Date(item.optLong("at"))),14,true);label(previous,format(item),16,false);}
    }
    void stage(String text){runOnUiThread(()->{if(!isDestroyed())phase.setText(text);});}
    int transfer(String path,byte[] upload) throws IOException {
        HttpURLConnection conn=(HttpURLConnection)new URL(BASE+path).openConnection();
        conn.setConnectTimeout(12000);conn.setReadTimeout(25000);conn.setUseCaches(false);conn.setInstanceFollowRedirects(false);conn.setRequestProperty("Accept-Encoding","identity");
        try{
            if(upload!=null){conn.setRequestMethod("POST");conn.setDoOutput(true);conn.setFixedLengthStreamingMode(upload.length);
                conn.setRequestProperty("Content-Type","application/octet-stream");try(OutputStream out=conn.getOutputStream()){out.write(upload);}}
            if(conn.getResponseCode()/100!=2)throw new IOException("Measurement service returned "+conn.getResponseCode());
            int count=0,n;byte[] buffer=new byte[32768];try(InputStream in=conn.getInputStream()){
                while((n=in.read(buffer))!=-1){count+=n;if(count>8_000_000 || Thread.currentThread().isInterrupted())throw new IOException("Transfer interrupted");}
            }return count;
        }finally{conn.disconnect();}
    }
    double elapsed(long start){return Math.max(0.01,(SystemClock.elapsedRealtimeNanos()-start)/1e6);}
    void run(){
        start.setEnabled(false);worker.submit(()->{
            try{
                stage("Measuring latency…");double[] ms=new double[5];double jitter=0;
                for(int i=0;i<ms.length;i++){long clock=SystemClock.elapsedRealtimeNanos();transfer("download?bytes=0&t="+clock,null);
                    ms[i]=elapsed(clock);if(i>0)jitter+=Math.abs(ms[i]-ms[i-1]);}
                Arrays.sort(ms);stage("Measuring download…");long clock=SystemClock.elapsedRealtimeNanos();
                int bytes=transfer("download?bytes=8000000&t="+clock,null);if(bytes!=8_000_000)throw new IOException("Incomplete response");
                double down=bytes*0.008/elapsed(clock);stage("Measuring upload…");
                byte[] payload=new byte[1_000_000];new SecureRandom().nextBytes(payload);clock=SystemClock.elapsedRealtimeNanos();transfer("upload",payload);
                JSONObject result=new JSONObject().put("at",System.currentTimeMillis()).put("latency",ms[2]).put("jitter",jitter/4).put("down",down).put("up",payload.length*0.008/elapsed(clock));
                JSONArray next=new JSONArray().put(result),old=history();for(int i=0;i<Math.min(19,old.length());i++)next.put(old.get(i));
                getPreferences(0).edit().putString("history",next.toString()).apply();stage("Test complete");
            }catch(Exception e){stage("Could not finish the test. "+e.getMessage());}
            finally{runOnUiThread(()->{if(!isDestroyed()){start.setEnabled(true);render();}});}
        });
    }
    @Override protected void onDestroy(){worker.shutdownNow();super.onDestroy();}
}
