import { useEffect, useState } from "react";
import { ProviderPreset, Settings, getProviders, getSettings, putSettings } from "../api";
import type { Connection } from "../shell";

type Step = "welcome" | "you" | "ai" | "control" | "voice" | "done";
const ORDER: Step[] = ["welcome", "you", "ai", "control", "voice", "done"];

/** First-run setup for a new install: who you are, the AI gateway, permission defaults and current voice availability. Shown once (and
 *  again from Settings > System). Every step can be skipped; everything is also in Settings. */
export default function Onboarding({ conn, onChanged }: { conn: Connection | null; onChanged: () => void }) {
  const [open, setOpen] = useState(false);
  const [step, setStep] = useState<Step>("welcome");
  const [s, setS] = useState<Settings | null>(null);
  const [presets, setPresets] = useState<ProviderPreset[]>([]);
  const [name, setName] = useState("");
  const [address, setAddress] = useState("sir");
  const [provider, setProvider] = useState("gateway");
  const [baseUrl, setBaseUrl] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!conn) return;
    Promise.all([getSettings(conn), getProviders(conn)])
      .then(([fresh, ps]) => {
        setS(fresh);
        setPresets(ps);
        setName(fresh.user_name);
        setAddress(fresh.address || "sir");
        setProvider(fresh.provider);
        setBaseUrl(fresh.base_url);
        if (!fresh.onboarded) setOpen(true);
      })
      .catch(() => {});
    const again = () => {
      setStep("welcome");
      setOpen(true);
    };
    window.addEventListener("jarvis:onboarding", again);
    return () => window.removeEventListener("jarvis:onboarding", again);
  }, [conn]);

  if (!open || !conn || !s) return null;
  const preset = presets.find((p) => p.id === provider);
  const next = () => setStep(ORDER[Math.min(ORDER.indexOf(step) + 1, ORDER.length - 1)]);
  const back = () => setStep(ORDER[Math.max(ORDER.indexOf(step) - 1, 0)]);
  const run = async (fn: () => Promise<unknown>) => {
    setBusy(true);
    setError(null);
    try {
      await fn();
      onChanged();
      next();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  const finish = async () => {
    await putSettings(conn, { onboarded: true }).catch(() => {});
    onChanged();
    setOpen(false);
  };

  return (
    <div className="onboard-backdrop">
      <div className="onboard glass" role="dialog" aria-label="Set up AERON">
        <div className="onboard-steps">{ORDER.map((x) => <i key={x} className={x === step ? "on" : ORDER.indexOf(x) < ORDER.indexOf(step) ? "done" : ""} />)}</div>

        {step === "welcome" && (
          <>
            <h2>Hello. I'm AERON.</h2>
            <p>I live on this PC: I talk with you, remember what matters to you, and use your apps, files and the web when you ask. A few quick choices and we're ready. You can change all of it later in Settings.</p>
            <div className="field-row"><button onClick={next}>LET'S GO</button><button className="ghost" onClick={finish}>SKIP SETUP</button></div>
          </>
        )}

        {step === "you" && (
          <>
            <h2>Who am I working for?</h2>
            <label><span>Your name</span><input value={name} maxLength={80} onChange={(e) => setName(e.target.value)} /></label>
            <label><span>What should I call you?</span><input value={address} maxLength={40} placeholder="sir" onChange={(e) => setAddress(e.target.value)} /></label>
            <div className="field-row">
              <button className="ghost" onClick={back}>BACK</button>
              <button disabled={busy} onClick={() => run(() => putSettings(conn, { user_name: name.trim(), address: address.trim() || "sir" }))}>NEXT</button>
            </div>
          </>
        )}

        {step === "ai" && (
          <>
            <h2>My brain</h2>
            <p className="dim small">AERON uses your existing OmniRoute gateway at 127.0.0.1:20128. Configure a remote, no-cost model route in OmniRoute first; AERON does not install models or store provider keys.</p>
            <label>
              <span>Service</span>
              <select value={provider} onChange={(e) => { setProvider(e.target.value); setBaseUrl(presets.find((p) => p.id === e.target.value)?.base_url ?? ""); }}>
                {presets.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
              </select>
            </label>
            {preset && !preset.needs_key && (
              <label><span>Existing OmniRoute address</span><input value={baseUrl} spellCheck={false} readOnly placeholder="http://127.0.0.1:20128/v1" /></label>
            )}
            <div className="field-row">
              <button className="ghost" onClick={back}>BACK</button>
              <button className="ghost" onClick={next}>LATER</button>
              <button disabled={busy || !preset || (preset.id === "gateway" && !baseUrl.trim())} onClick={() => run(() => putSettings(conn, { provider, ...(preset && !preset.needs_key ? { base_url: baseUrl.trim() } : {}) }))}>{busy ? "CHECKING…" : "CHECK GATEWAY"}</button>
            </div>
          </>
        )}

        {step === "control" && (
          <>
            <h2>What may I do on this PC?</h2>
            <p className="dim small">AERON asks before every mapped action. High-risk actions remain approval-gated. There is no Full Control bypass in this build.</p>
            <p className="dim small">Fine-tune each kind of action later in Settings › PC control & safety.</p>
            <div className="field-row">
              <button className="ghost" onClick={back}>BACK</button>
              <button disabled={busy} onClick={() => run(() => putSettings(conn, { full_control: false }))}>NEXT</button>
            </div>
          </>
        )}

        {step === "voice" && (
          <>
            <h2>Voice</h2>
            <p className="dim small">Voice input, local speech models and spoken briefings are disabled in this migration build. A remote, no-cost voice route must be separately validated before enablement.</p>
            <p className="dim small">Typed chat is available once the existing OmniRoute endpoint has a working remote model configured.</p>
            <div className="field-row">
              <button className="ghost" onClick={back}>BACK</button>
              <button disabled={busy} onClick={() => run(() => putSettings(conn, { voice_enabled: false, startup_briefing: false, full_control: false }))}>NEXT</button>
            </div>
          </>
        )}

        {step === "done" && (
          <>
            <h2>All set{name.trim() ? `, ${name.trim()}` : ""}.</h2>
            <p>Talk to me or type. Ctrl+Alt+Shift+S stops anything I'm doing, from any app.</p>
            <div className="field-row"><button onClick={finish}>START</button></div>
          </>
        )}
        {error && <p className="bad small">{error}</p>}
      </div>
    </div>
  );
}
