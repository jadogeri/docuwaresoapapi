import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Activity,
  CheckCircle2,
  Code2,
  Database,
  FileSearch,
  RefreshCw,
  Server,
  ShieldAlert,
  Users,
} from 'lucide-react';
import { useGetAuditLogsQuery, useGetSystemStatusQuery } from '../redux/api/admin/adminApiSlice';
import { useCurrentUserQuery } from '../redux/api/auth/authApiSlice';
import type { HealthReport } from '../types/models';

export const DashboardPage: React.FC = () => {
  const { data: session } = useCurrentUserQuery();
  const { data: status } = useGetSystemStatusQuery();
  const { data: audits = [] } = useGetAuditLogsQuery(10);
  const [health, setHealth] = useState<HealthReport | null>(null);
  const [loadingHealth, setLoadingHealth] = useState(false);

  const fetchHealth = async () => {
    setLoadingHealth(true);
    try {
      const res = await fetch('/healthz');
      const json = await res.json();
      setHealth(json);
    } catch {
      setHealth(null);
    } finally {
      setLoadingHealth(false);
    }
  };

  useEffect(() => {
    fetchHealth();
  }, []);

  const isRoot = session?.user?.role?.toLowerCase() === 'root';

  return (
    <div className="max-w-7xl mx-auto space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="text-2xl font-bold text-white tracking-tight">System Overview</h2>
          <p className="text-xs text-slate-400">
            {status
              ? `${status.service} v${status.version} • ${status.environment} • Trace ${status.traceId}`
              : 'OPAOWebService v2.0.0 Operational Console'}
          </p>
        </div>
        <button
          onClick={fetchHealth}
          disabled={loadingHealth}
          className="inline-flex items-center gap-2 px-3.5 py-2 rounded-lg text-xs font-medium bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200 transition cursor-pointer"
        >
          <RefreshCw className={`w-3.5 h-3.5 ${loadingHealth ? 'animate-spin' : ''}`} />
          Refresh Health
        </button>
      </div>

      {/* Health Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {(health?.checks || []).map((c) => {
          const isHealthy = c.status === 'Healthy';
          return (
            <div key={c.name} className="bg-slate-900 border border-slate-800 rounded-xl p-4 space-y-2">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-slate-400 flex items-center gap-1.5">
                  <Database className="w-3.5 h-3.5 text-indigo-400" />
                  {c.name}
                </span>
                {isHealthy ? (
                  <CheckCircle2 className="w-4 h-4 text-emerald-400" />
                ) : (
                  <ShieldAlert className="w-4 h-4 text-amber-400" />
                )}
              </div>
              <div className="text-sm font-bold text-white">{c.status}</div>
              <p className="text-[11px] text-slate-400 line-clamp-2">{c.description}</p>
            </div>
          );
        })}
      </div>

      {/* Quick Launch Cards */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
        <Link
          to="/soap-tester"
          className="group bg-slate-900 hover:bg-slate-800/80 border border-slate-800 hover:border-indigo-500/50 rounded-xl p-5 transition space-y-2"
        >
          <Code2 className="w-6 h-6 text-indigo-400" />
          <h3 className="text-sm font-bold text-white group-hover:text-indigo-300">
            SOAP WSDL Workbench
          </h3>
          <p className="text-xs text-slate-400">
            Test CoreWCF /OPAOService.svc operations with automatic WSDL parsing and JWT Bearer injection.
          </p>
        </Link>

        <Link
          to="/logs"
          className="group bg-slate-900 hover:bg-slate-800/80 border border-slate-800 hover:border-indigo-500/50 rounded-xl p-5 transition space-y-2"
        >
          <Activity className="w-6 h-6 text-emerald-400" />
          <h3 className="text-sm font-bold text-white group-hover:text-emerald-300">
            Telemetry &amp; Exception Logs
          </h3>
          <p className="text-xs text-slate-400">
            Inspect structured Serilog JSON logs with parcel filtering, tier breakdown, and stack trace inspection.
          </p>
        </Link>

        {isRoot ? (
          <Link
            to="/admin/users"
            className="group bg-slate-900 hover:bg-slate-800/80 border border-slate-800 hover:border-amber-500/50 rounded-xl p-5 transition space-y-2"
          >
            <Users className="w-6 h-6 text-amber-400" />
            <h3 className="text-sm font-bold text-white group-hover:text-amber-300">
              Root User &amp; Role Console
            </h3>
            <p className="text-xs text-slate-400">
              Create, disable, delete users, reset user passwords, create custom roles, and elevate privileges.
            </p>
          </Link>
        ) : (
          <Link
            to="/audit"
            className="group bg-slate-900 hover:bg-slate-800/80 border border-slate-800 hover:border-indigo-500/50 rounded-xl p-5 transition space-y-2"
          >
            <FileSearch className="w-6 h-6 text-sky-400" />
            <h3 className="text-sm font-bold text-white group-hover:text-sky-300">
              Valuation Audit Trail
            </h3>
            <p className="text-xs text-slate-400">
              Review immutable WHO/WHEN/ParcelId valuation updates and administrative audit history.
            </p>
          </Link>
        )}
      </div>

      {/* Recent Audit Activity */}
      <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden">
        <div className="px-5 py-3.5 border-b border-slate-800 flex items-center justify-between">
          <span className="text-xs font-semibold uppercase tracking-wider text-slate-300 flex items-center gap-2">
            <Server className="w-4 h-4 text-indigo-400" />
            Recent Audit Events
          </span>
          <Link to="/audit" className="text-xs text-indigo-400 hover:text-indigo-300 font-medium">
            View All →
          </Link>
        </div>
        <div className="divide-y divide-slate-800">
          {audits.length === 0 ? (
            <p className="p-6 text-xs text-slate-500 text-center">No audit entries recorded yet.</p>
          ) : (
            audits.slice(0, 6).map((a) => (
              <div key={a.id} className="px-5 py-3 flex flex-wrap items-center justify-between gap-2 text-xs">
                <div className="space-y-0.5">
                  <span className="font-semibold text-white">{a.action}</span>
                  <p className="text-slate-400">{a.message}</p>
                </div>
                <div className="flex items-center gap-3">
                  <span
                    className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                      a.status === 'SUCCESS'
                        ? 'bg-emerald-500/20 text-emerald-300'
                        : 'bg-red-500/20 text-red-300'
                    }`}
                  >
                    {a.status}
                  </span>
                  <span className="text-[11px] text-slate-500">
                    {a.actor} • {new Date(a.timestamp).toLocaleString()}
                  </span>
                </div>
              </div>
            ))
          )}
        </div>
      </div>
    </div>
  );
};
