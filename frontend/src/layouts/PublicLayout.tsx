import { Outlet } from 'react-router-dom'
import { ShieldAlert, Brain, ShieldCheck, WifiOff } from 'lucide-react'

export function PublicLayout() {
  return (
    <div className="min-h-screen bg-[radial-gradient(circle_at_top_left,_rgba(37,99,235,0.12),_transparent_32%),radial-gradient(circle_at_top_right,_rgba(249,115,22,0.10),_transparent_24%),linear-gradient(180deg,_#f8fafc_0%,_#eef2ff_100%)] text-slate-900 dark:bg-[radial-gradient(circle_at_top_left,_rgba(37,99,235,0.20),_transparent_32%),linear-gradient(180deg,_#020617_0%,_#0f172a_100%)] dark:text-slate-50">
      <div className="mx-auto grid min-h-screen w-full max-w-7xl gap-8 px-4 py-6 lg:grid-cols-[1.05fr_0.95fr] lg:px-6 lg:py-8">
        <section className="hidden rounded-[2rem] border border-white/60 bg-slate-950/95 p-8 text-white shadow-[0_24px_80px_rgba(15,23,42,0.22)] lg:flex lg:flex-col lg:justify-between">
          <div className="space-y-6">
            <div className="inline-flex items-center gap-3 rounded-full border border-white/10 bg-white/5 px-4 py-2 text-xs font-semibold uppercase tracking-[0.24em] text-white/70">
              <ShieldAlert className="h-4 w-4" />
              Campus Emergency Response
            </div>
            <div className="max-w-2xl space-y-4">
              <h1 className="text-5xl font-semibold leading-tight">
                AI-Powered Campus Emergency Response with Gemma 4
              </h1>
              <p className="max-w-xl text-base leading-7 text-white/70">
                Report campus emergencies and receive instant AI-powered incident analysis, severity assessment, first-aid guidance, and dispatcher recommendations using Google Gemma 4—even in low-connectivity environments.
              </p>
              <div className="pt-2">
                <div className="inline-flex items-center gap-2 rounded-full border border-violet-400/30 bg-violet-500/10 px-3.5 py-1.5 text-xs font-medium text-violet-200 backdrop-blur-sm">
                  <Brain className="h-3.5 w-3.5 text-violet-400" />
                  <span>Powered by Google Gemma 4 • Offline AI for Campus Safety</span>
                </div>
              </div>
            </div>

            <div className="grid gap-4 sm:grid-cols-3">
              {[
                {
                  icon: Brain,
                  title: 'AI Emergency Analysis',
                  text: 'Gemma 4 instantly analyzes emergency reports and recommends the best emergency response.',
                },
                {
                  icon: ShieldCheck,
                  title: 'Smart Incident Assessment',
                  text: 'Automatically classifies emergencies, predicts severity, and prioritizes response actions.',
                },
                {
                  icon: WifiOff,
                  title: 'Offline AI Ready',
                  text: 'Runs with local Gemma 4 inference to remain useful even in low-connectivity environments.',
                },
              ].map((item) => (
                <div key={item.title} className="rounded-2xl border border-white/10 bg-white/5 p-4 flex flex-col justify-between">
                  <div>
                    <item.icon className="h-5 w-5 text-violet-400" />
                    <p className="mt-3 text-sm font-semibold text-white">{item.title}</p>
                  </div>
                  <p className="mt-1 text-xs leading-5 text-white/60">{item.text}</p>
                </div>
              ))}
            </div>
          </div>

          <p className="text-xs uppercase tracking-[0.22em] text-white/40">
            CEARCS AI • Build with Gemma
          </p>
        </section>

        <section className="flex items-center justify-center">
          <div className="w-full max-w-xl">
            <Outlet />
          </div>
        </section>
      </div>
    </div>
  )
}
