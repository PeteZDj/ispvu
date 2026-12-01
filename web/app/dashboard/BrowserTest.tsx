"use client";

import Link from "next/link";
import { Activity, ArrowDown, ArrowUp, Clock3, Gauge, History, LockKeyhole, RotateCw, ShieldCheck } from "lucide-react";
import { useEffect, useMemo, useState } from "react";

type TestResult = {
  id: string;
  at: string;
  download: number;
  upload: number;
  latency: number;
  jitter: number;
};

function apiBase() {
  if (process.env.NEXT_PUBLIC_API_URL) return process.env.NEXT_PUBLIC_API_URL;
  if (typeof window !== "undefined" && (window.location.hostname === "localhost" || window.location.hostname === "127.0.0.1"))
    return "http://127.0.0.1:5074/api/v1/speed";
  return "/api/v1/speed";
}

function Logo() {
  return <Link className="brand" href="/"><span className="brandMark">IV</span><span>ISPvu</span></Link>;
}

export default function BrowserTest() {
  const [history, setHistory] = useState<TestResult[]>([]);
  const [phase, setPhase] = useState("Ready to test");
  const [running, setRunning] = useState(false);
  const [error, setError] = useState("");
  const [liveValue, setLiveValue] = useState(0);
  const [showAll, setShowAll] = useState(false);
  const [confirmClear, setConfirmClear] = useState(false);

  useEffect(() => {
    try {
      const saved: unknown = JSON.parse(localStorage.getItem("ispvu-browser-history") || "[]");
      if (Array.isArray(saved)) setHistory(saved.filter((r): r is TestResult =>
        r && typeof r.id === "string" && Number.isFinite(Date.parse(r.at)) &&
        [r.download,r.upload,r.latency,r.jitter].every(v=>typeof v === "number" && Number.isFinite(v) && v>=0)).slice(0,30));
    } catch { /* Keep an empty local history. */ }
  }, []);

  const latest = history[0];
  const averages = useMemo(() => history.length ? {
    download: history.reduce((sum, x) => sum + x.download, 0) / history.length,
    upload: history.reduce((sum, x) => sum + x.upload, 0) / history.length,
    latency: history.reduce((sum, x) => sum + x.latency, 0) / history.length,
    jitter: history.reduce((sum, x) => sum + x.jitter, 0) / history.length,
  } : null, [history]);

  async function measureLatency() {
    const samples: number[] = [];
    for (let i = 0; i < 5; i++) {
      const start = performance.now();
      const response = await fetch(`${apiBase()}/download?bytes=0&t=${Date.now()}-${i}`, { cache: "no-store" });
      if (!response.ok) throw new Error("The ISPvu test server did not respond.");
      await response.arrayBuffer();
      samples.push(performance.now() - start);
    }
    const sorted = [...samples].sort((a,b) => a-b);
    return {
      latency: sorted[Math.floor(sorted.length / 2)],
      jitter: samples.slice(1).reduce((sum, value, i) => sum + Math.abs(value - samples[i]), 0) / (samples.length - 1),
    };
  }

  async function measureDownload() {
    const bytes = 8_000_000;
    const start = performance.now();
    const response = await fetch(`${apiBase()}/download?bytes=${bytes}&t=${Date.now()}`, { cache: "no-store" });
    if (!response.ok) throw new Error("Download measurement could not be completed.");
    const data = await response.arrayBuffer();
    const seconds = (performance.now() - start) / 1000;
    return data.byteLength * 8 / seconds / 1_000_000;
  }

  async function measureUpload() {
    const bytes = 1_000_000;
    const payload = new Uint8Array(bytes);
    for (let offset = 0; offset < payload.length; offset += 65_536)
      crypto.getRandomValues(payload.subarray(offset, Math.min(offset + 65_536, payload.length)));
    const start = performance.now();
    const response = await fetch(`${apiBase()}/upload`, { method: "POST", body: payload });
    if (!response.ok) throw new Error("Upload measurement could not be completed.");
    const seconds = (performance.now() - start) / 1000;
    return bytes * 8 / seconds / 1_000_000;
  }

  async function runTest() {
    if (running) return;
    setRunning(true);
    setError("");
    setLiveValue(0);
    try {
      setPhase("Measuring latency");
      const timing = await measureLatency();
      setLiveValue(timing.latency);
      setPhase("Measuring download");
      const download = await measureDownload();
      setLiveValue(download);
      setPhase("Measuring upload");
      const upload = await measureUpload();
      setLiveValue(upload);
      const result: TestResult = {
        id: crypto.randomUUID(), at: new Date().toISOString(),
        download: Number(download.toFixed(2)), upload: Number(upload.toFixed(2)),
        latency: Number(timing.latency.toFixed(2)), jitter: Number(timing.jitter.toFixed(2)),
      };
      const next = [result, ...history].slice(0, 30);
      setHistory(next);
      try { localStorage.setItem("ispvu-browser-history", JSON.stringify(next)); }
      catch { setError("Test finished. This browser could not save the history. You can still export it."); }
      setPhase("Test complete");
      setLiveValue(result.download);
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : "The browser test could not be completed.");
      setPhase("Test unavailable");
    } finally {
      setRunning(false);
    }
  }

  function clearHistory() {
    try { localStorage.removeItem("ispvu-browser-history"); }
    catch { setError("Browser storage is unavailable. History could not be cleared."); return; }
    setHistory([]);
    setShowAll(false);
    setConfirmClear(false);
    setLiveValue(0);
    setPhase("Ready to test");
  }

  function exportHistory() {
    const rows = history.map(r => [new Date(r.at).toISOString(),r.download,r.upload,r.latency,r.jitter].join(","));
    const csv = ["Time (UTC),Download (Mbps),Upload (Mbps),Latency (ms),Jitter (ms)",...rows].join("\n");
    const url = URL.createObjectURL(new Blob([csv],{type:"text/csv;charset=utf-8"}));
    const a=document.createElement("a"); a.href=url; a.download="ispvu-browser-history.csv"; a.click();
    setTimeout(()=>URL.revokeObjectURL(url),1000);
  }

  return (
    <main className="dashPage">
      <header className="dashHeader"><Logo /><nav><a className="active" href="#test">Live test</a><a href="#history">History</a><Link href="/#downloads">Desktop app</Link></nav><Link className="button small" href="/#downloads">Get background monitor</Link></header>
      <div className="dashMain">
        <div className="dashTitle"><div><h1>Browser speed test</h1><p>A lightweight check from this browser to your ISPvu server.</p></div><span className="statusBadge"><i /> Tab must remain open</span></div>

        <section className="dashMetrics">
          <div className="dashMetric"><span className="label">DOWNLOAD <ArrowDown size={16} /></span><strong>{latest ? latest.download.toFixed(1) : "—"} <small>Mbps</small></strong><p>{averages ? `${averages.download.toFixed(1)} Mbps local average` : "Run your first measurement"}</p></div>
          <div className="dashMetric"><span className="label">UPLOAD <ArrowUp size={16} /></span><strong>{latest ? latest.upload.toFixed(1) : "—"} <small>Mbps</small></strong><p>{averages ? `${averages.upload.toFixed(1)} Mbps local average` : "Measured after download"}</p></div>
          <div className="dashMetric"><span className="label">LATENCY <Activity size={16} /></span><strong>{latest ? latest.latency.toFixed(0) : "—"} <small>ms</small></strong><p>{latest ? (latest.latency < 40 ? "Excellent response time" : latest.latency < 80 ? "Good response time" : "Elevated response time") : "Five-sample median"}</p></div>
          <div className="dashMetric"><span className="label">JITTER <Gauge size={16} /></span><strong>{latest ? latest.jitter.toFixed(1) : "—"} <small>ms</small></strong><p>{averages ? `${averages.jitter.toFixed(1)} ms local average` : "Lower is more consistent"}</p></div>
        </section>

        <section className="testWorkspace" id="test">
          <div className="testPanel">
            <div className="panelHead"><div><h2>Connection measurement</h2><p>Uses about 9 MB of data per completed test</p></div><ShieldCheck size={20} color="#58eda7" /></div>
            <div className={`testDial ${running ? "testing" : ""}`}><span>{phase}</span><strong>{liveValue ? liveValue.toFixed(running ? 0 : 1) : "GO"}<small>{liveValue ? (phase.includes("latency") ? " ms" : " Mbps") : ""}</small></strong><p>{running ? "Keep this tab visible" : "Independent browser check"}</p></div>
            <div className="testControls"><button className="button" onClick={runTest} disabled={running}>{running ? <RotateCw size={17} /> : <Gauge size={17} />}{running ? "Testing…" : history.length ? "Test again" : "Start speed test"}</button></div>
            <p className={`testNote ${error ? "errorMessage" : ""}`}>{error || "Browser scheduling is not reliable when a tab is closed or suspended. Install the desktop monitor for continuous evidence."}</p>
          </div>
          <aside className="historyPanel" id="history">
            <div className="panelHead"><div><h2>Local history</h2><p>Stored only in this browser</p></div>{history.length > 0 && <div className="historyTools"><button className="githubLink" onClick={exportHistory}>Export CSV</button><button className="githubLink" disabled={running} onClick={()=>confirmClear ? clearHistory() : setConfirmClear(true)}>{confirmClear ? "Confirm clear" : "Clear"}</button>{confirmClear && <button className="githubLink" onClick={()=>setConfirmClear(false)}>Cancel</button>}</div>}</div>
            {history.length === 0 ? <div className="emptyHistory"><History size={28} /><span>Your recent browser tests<br />will appear here.</span></div> : <div className="historyList">{history.slice(0,showAll ? 30 : 6).map(item => <div className="historyItem" key={item.id}><div><b>{new Date(item.at).toLocaleDateString(undefined,{weekday:'short',month:'short',day:'numeric'})}</b><span>{new Date(item.at).toLocaleTimeString()} · {item.latency.toFixed(0)} ms latency</span></div><strong>{item.download.toFixed(1)} Mbps<small>{item.upload.toFixed(1)} UP</small></strong></div>)}</div>}
            {history.length > 6 && <button className="githubLink" onClick={()=>setShowAll(!showAll)}>{showAll ? "Show recent six" : "Show all " + history.length + " tests"}</button>}
          </aside>
        </section>
        <div className="privacyStrip"><LockKeyhole size={19} /><div><b>Your browser-test history is private to this browser.</b><span>Clearing site data removes it. The desktop app uses a durable, tamper-evident local database.</span></div></div>
      </div>
    </main>
  );
}
