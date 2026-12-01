import Link from "next/link";
import {
  Activity, ArrowDown, ArrowRight, ArrowUp, BarChart3, Check, ChevronRight,
  Clock3, Cloud, Database, Download, FileCheck2, Gauge, Github, Globe2,
  Laptop, LockKeyhole, Menu, Radio, Server, ShieldCheck, Wifi
} from "lucide-react";

const releases = "https://github.com/PeteZDj/ispvu/releases/latest";

const bars = [52, 64, 58, 73, 68, 81, 76, 89, 83, 91, 80, 94, 88, 97, 92, 100, 93, 98];

function Logo() {
  return <Link className="brand" href="/" aria-label="ISPvu home"><span className="brandMark">IV</span><span>ISPvu</span></Link>;
}

function ProductPreview() {
  return (
    <div className="previewShell" aria-label="ISPvu dashboard preview">
      <div className="previewTopbar">
        <Logo />
        <div className="previewTabs"><span className="active">Overview</span><span>History</span><span>Reports</span></div>
        <span className="monitorPill"><i /> Monitoring</span>
      </div>
      <div className="previewBody">
        <div className="previewHeading"><div><span className="overline">CONNECTION OVERVIEW</span><h3>Home fibre</h3></div><span className="datePill">Last 7 days</span></div>
        <div className="metricGrid">
          <div className="metric"><span><ArrowDown size={15} /> DOWNLOAD</span><strong>87.4 <small>Mbps</small></strong><em className="good">87% of plan</em></div>
          <div className="metric"><span><ArrowUp size={15} /> UPLOAD</span><strong>18.9 <small>Mbps</small></strong><em>20 Mbps plan</em></div>
          <div className="metric"><span><Activity size={15} /> LATENCY</span><strong>24 <small>ms</small></strong><em className="good">Excellent</em></div>
          <div className="metric"><span><ShieldCheck size={15} /> AVAILABILITY</span><strong>99.1<small>%</small></strong><em>216 samples</em></div>
        </div>
        <div className="previewLower">
          <div className="chartCard">
            <div className="chartTitle"><div><b>Performance over time</b><small>Download throughput</small></div><span><i /> Actual speed</span></div>
            <div className="barChart">{bars.map((height, index) => <i key={index} style={{ height: `${height}%` }} />)}<span className="goalLine"><b>80 Mbps goal</b></span></div>
            <div className="chartAxis"><span>MON</span><span>TUE</span><span>WED</span><span>THU</span><span>FRI</span><span>SAT</span><span>SUN</span></div>
          </div>
          <div className="servicesCard">
            <div className="chartTitle"><div><b>Service reachability</b><small>Response time</small></div></div>
            {[['G','Google','21 ms'],['Y','YouTube','28 ms'],['N','Netflix','31 ms'],['M','Microsoft','37 ms']].map(([initial,name,time]) => (
              <div className="serviceRow" key={name}><span>{initial}</span><div><b>{name}</b><small>Online</small></div><em>{time}</em></div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}

export default function Home() {
  return (
    <main>
      <header className="siteHeader">
        <nav className="navWrap">
          <Logo />
          <div className="navLinks"><a href="#how">How it works</a><a href="#evidence">Evidence</a><a href="#downloads">Downloads</a><a href="#methodology">Methodology</a></div>
          <div className="navActions"><a className="githubLink" href="https://github.com/PeteZDj/ispvu"><Github size={17} /> GitHub</a><Link className="button small" href="/dashboard/">Open web test <ArrowRight size={16} /></Link></div>
          <button className="mobileMenu" aria-label="Open navigation"><Menu /></button>
        </nav>
      </header>

      <section className="hero">
        <div className="heroGlow" />
        <div className="heroCopy">
          <div className="eyebrowPill"><span>●</span> Independent. Private. Yours.</div>
          <h1>Know the connection<br /><em>you actually get.</em></h1>
          <p>ISPvu quietly measures your internet over time and turns every slowdown, outage and good day into clear evidence you can trust.</p>
          <div className="heroActions"><a className="button" href="#downloads"><Download size={18} /> Download ISPvu</a><Link className="textButton" href="/dashboard/"><Gauge size={18} /> Test in your browser <ChevronRight size={17} /></Link></div>
          <div className="trustLine"><span><Check size={14} /> No account required</span><span><Check size={14} /> Open source</span><span><Check size={14} /> Local-first</span></div>
        </div>
        <ProductPreview />
      </section>

      <section className="proofBar">
        <p>Built to check the services people rely on</p>
        <div><span>Google</span><span>YouTube</span><span>Netflix</span><span>Microsoft</span><span>Amazon</span><span>+ your ISP</span></div>
      </section>

      <section className="section" id="how">
        <div className="sectionIntro"><span className="sectionTag">HOW IT WORKS</span><h2>A clearer picture than<br />one lucky speed test.</h2><p>One test is a moment. ISPvu builds a record—at different times, to different destinations, under real-world conditions.</p></div>
        <div className="stepsGrid">
          <article><span className="stepNumber">01</span><div className="featureIcon"><Clock3 /></div><h3>Measure quietly</h3><p>Schedule lightweight checks throughout the day. Set quiet hours, bandwidth limits and metered-network rules.</p></article>
          <article><span className="stepNumber">02</span><div className="featureIcon"><BarChart3 /></div><h3>See the pattern</h3><p>Compare median, peak and off-peak performance—not just an average that hides bad evenings.</p></article>
          <article><span className="stepNumber">03</span><div className="featureIcon"><FileCheck2 /></div><h3>Share the evidence</h3><p>Export clear CSV and evidence reports with timestamps, methods, endpoints and integrity hashes.</p></article>
        </div>
      </section>

      <section className="splitSection" id="evidence">
        <div className="evidencePanel">
          <span className="sectionTag">EVIDENCE, NOT ACCUSATIONS</span>
          <h2>Your connection,<br />measured honestly.</h2>
          <p>ISPvu records what your device observed and explains the limits of every result. It never guesses why a connection was slow.</p>
          <ul>
            <li><ShieldCheck /><div><b>Tamper-evident history</b><span>Every result links to the previous record with a cryptographic hash.</span></div></li>
            <li><Database /><div><b>Local by default</b><span>Your monitoring history stays on your computer unless you choose to sync it.</span></div></li>
            <li><Radio /><div><b>Context-aware results</b><span>Endpoints, network type, failures and excluded samples remain visible.</span></div></li>
          </ul>
        </div>
        <div className="reportMock">
          <div className="reportPage">
            <div className="reportHead"><Logo /><span>VERIFIED REPORT</span></div>
            <h3>Internet performance summary</h3><p className="reportPeriod">01–30 June 2026 · Home fibre</p>
            <div className="reportScore"><div><strong>81<small>%</small></strong><span>median plan delivery</span></div><div className="scoreRing">B<span>CONSISTENCY</span></div></div>
            <div className="reportRows"><span>Valid measurements <b>216</b></span><span>Below target <b>41</b></span><span>Sampled availability <b>99.1%</b></span><span>Median latency <b>24 ms</b></span></div>
            <div className="miniBars">{bars.slice(0,12).map((height,index)=><i key={index} style={{height:`${Math.max(20,height)}%`}} />)}</div>
            <div className="reportSeal"><LockKeyhole size={15} /><span>Integrity verified · Method v1.0</span></div>
          </div>
        </div>
      </section>

      <section className="section downloadSection" id="downloads">
        <div className="sectionIntro centered"><span className="sectionTag">DOWNLOAD ISPvu</span><h2>Keep watch, even when<br />the browser is closed.</h2><p>The desktop monitor runs in the background, stores results locally and gives you the complete picture.</p></div>
        <div className="downloadGrid">
          <a className="downloadCard featured" href={`${releases}/download/ISPvu-win-x64-Setup.exe`}><span className="recommended">RECOMMENDED</span><div className="osIcon"><Laptop /></div><div><h3>Windows</h3><p>Windows 10 and 11 · x64</p></div><Download /><small>Windows installer</small></a>
          <a className="downloadCard" href={`${releases}/download/ISPvu-osx-arm64-Setup.pkg`}><div className="osIcon"><Laptop /></div><div><h3>macOS · ARM</h3><p>Apple silicon</p></div><Download /><small>Mac installer</small></a>
          <a className="downloadCard" href={`${releases}/download/ISPvu-osx-x64-Setup.pkg`}><div className="osIcon"><Laptop /></div><div><h3>macOS</h3><p>macOS 12+ · Intel</p></div><Download /><small>Mac installer</small></a>
          <a className="downloadCard" href={`${releases}/download/ISPvu-linux-x64.AppImage`}><div className="osIcon"><Server /></div><div><h3>Linux</h3><p>Ubuntu, Debian and more</p></div><Download /><small>AppImage</small></a>
        </div>
        <p className="requirements">Installers include the runtime and automatic updates. <a href={releases}>View every release and checksum <ArrowRight size={13} /></a></p>
      </section>

      <section className="methodSection" id="methodology">
        <div><span className="sectionTag">OPEN METHODOLOGY</span><h2>Trust should be inspectable.</h2><p>ISPvu is open source. Its calculations, endpoint definitions, exclusions and report format can be reviewed by anyone.</p><a className="textButton" href="https://github.com/PeteZDj/ispvu"><Github size={18} /> Review the source <ArrowRight size={16} /></a></div>
        <div className="methodGrid"><span><Globe2 />Regional throughput server</span><span><Activity />Idle latency and jitter</span><span><Cloud />Service reachability</span><span><Wifi />Network context</span></div>
      </section>

      <footer><div className="footerTop"><Logo /><p>Independent internet performance monitoring.<br />Made for connections that deserve accountability.</p><div><a href="#how">Product</a><a href="#methodology">Methodology</a><a href="https://github.com/PeteZDj/ispvu">GitHub</a><a href="mailto:peteng24@gmail.com">Contact</a></div></div><div className="footerBottom"><span>© 2026 Afrosoftware. ISPvu reports observations, not causes.</span><span>Privacy-first · Open source</span></div></footer>
    </main>
  );
}
