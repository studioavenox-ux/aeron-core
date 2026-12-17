import { useEffect, useState } from "react";
import { ProviderPreset, Settings, getProviders, getSettings, putSettings } from "../api";
import type { Connection } from "../shell";

type Step = "welcome" | "you" | "ai" | "control" | "done";
const ORDER: Step[] = ["welcome", "you", "ai", "control", "done"];
const OMNIROUTE_URL = "http://127.0.0.1:20128/v1";

/** AERON first-run setup. Model inference is routed only through the existing OmniRoute gateway.
 *  Voice and broad full-control mode are intentionally disabled in this build. */
export default function Onboarding({ conn, onChanged }: { conn: Connection | null; onChanged: () => void }) {
  const [open, setOpen] = useState(false);
  const [step, setStep] = useState<Step>("welcome");
  const [s, setS] = useState<Settings | null>(null);
  const [presets, setPresets] = useState<ProviderPreset[]>([]);
  const [name, setName] = useState("");
  const [address, setAddress] = useState("sir");
  const [key, setKey] = useState("");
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
        if (!fresh.onboarded) setOpen(true);
      })
      .catch(() => {});
    const again = () => {
      setStep("welcome");
      setOpen(true);
    };
    window.addEventListener("aeron:onboarding", again);
    return () => window.removeEventListener("aeron:onboarding", again);
  }, [conn]);

  if (!open || !conn || !s) return null;
  const gateway = presets.find((p) => p.id === "gateway");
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
    await putSettings(conn, { onboarded: true, full_control: false, voice_enabled: false, startup_briefing: false }).catch(() => {});
    onChanged();
    setOpen(false);
  };

  return (
    <div className="onboard-backdrop">
      <div className="onboard glass" role="dialog" aria-label="Set up AERON">
        <div className="onboard-steps">{ORDER.map((x) => <i key={x} className={x === step ? "on" : ORDER.indexOf(x) < ORDER.indexOf(step) ? "done" : ""} />)}</div>

        {step === "welcome" && (
          <>
            <h2>Welcome to AERON.</h2>
            <p>Your desktop assistant for research, memory, workflows and PC tasks. AERON uses your existing OmniRoute gateway for remote AI inference; it does not run local language models.</p>
            <div className="field-row"><button onClick={next}>LET'S GO</button><button className="ghost" onClick={finish}>SKIP SETUP</button></div>
          </>
        )}

        {step === "you" && (
          <>
            <h2>Owner profile</h2>
            <label><span>Your name</span><input value={name} maxLength={80} onChange={(e) => setName(e.target.value)} /></label>
            <label><span>How should AERON address you?</span><input value={address} maxLength={40} placeholder="sir" onChange={(e) => setAddress(e.target.value)} /></label>
            <div className="field-row">
              <button className="ghost" onClick={back}>BACK</button>
              <button disabled={busy} onClick={() => run(() => putSettings(conn, { user_name: name.trim(), address: address.trim() || "sir" }))}>NEXT</button>
            </div>
          </>
        )}

        {step === "ai" && (
          <>
            <h2>AI connection</h2>
            <p className="dim small">AERON sends model requests only to the OmniRoute gateway already running on your PC. Choose free remote routes inside OmniRoute itself. AERON will not call paid providers directly or download local model weights.</p>
            <label><span>Gateway</span><input value={gateway?.name ?? "OmniRoute"} readOnly /></label>
            <label><span>Local gateway address</span><input value={OMNIROUTE_URL} readOnly spellCheck={false} /></label>
            <label><span>Gateway token (only when your existing gateway requires one)</span><input type="password" autoComplete="off" spellCheck={false} value={key} onChange={(e) => setKey(e.target.value)} placeholder={s.has_api_key && s.provider === "gateway" ? "A token is already saved" : "Optional gateway token"} /></label>
            <div className="field-row">
              <button className="ghost" onClick={back}>BACK</button>
              <button className="ghost" onClick={next}>LATER</button>
              <button disabled={busy} onClick={() => run(() => putSettings(conn, { provider: "gateway", base_url: OMNIROUTE_URL, ...(key.trim() ? { api_key: key.trim() } : {}) }))}>
                {busy ? "CHECKING…" : "CONNECT"}
              </button>
            </div>
          </>
        )}

        {step === "control" && (
          <>
            <h2>Owner-controlled permissions</h2>
            <p className="dim small">Consequential actions start at Ask. You approve each action before it runs. Broad full-control mode is unavailable; sensitive operations remain locked to explicit approval.</p>
            <div className="field-row">
              <button className="ghost" onClick={back}>BACK</button>
              <button disabled={busy} onClick={() => run(() => putSettings(conn, { full_control: false, voice_enabled: false, startup_briefing: false }))}>NEXT</button>
            </div>
          </>
        )}

        {step === "done" && (
          <>
            <h2>AERON is configured{name.trim() ? `, ${name.trim()}` : ""}.</h2>
            <p>Voice remains disabled until a remote-only, no-cost speech route is verified. Select an available model through the OmniRoute connection before starting a chat.</p>
            <div className="field-row"><button onClick={finish}>START AERON</button></div>
          </>
        )}
        {error && <p className="bad small">{error}</p>}
      </div>
    </div>
  );
}
