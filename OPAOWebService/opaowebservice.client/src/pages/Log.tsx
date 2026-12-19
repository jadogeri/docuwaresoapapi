import React, { useMemo, useState } from 'react';
import { RefreshCw, Search, X } from 'lucide-react';
import { useGetLogsQuery } from '../redux/api/admin/adminApiSlice';
import type { LogEntry } from '../types/models';

export default function ExceptionDashboard() {
  const { data: logs = [], isLoading, refetch, isFetching } = useGetLogsQuery();
  const [searchTerm, setSearchTerm] = useState('');
  const [selectedTier, setSelectedTier] = useState('All');
  const [sortOrder, setSortOrder] = useState<'desc' | 'asc'>('desc');
  const [pageSize, setPageSize] = useState(15);
  const [currentPage, setCurrentPage] = useState(1);
  const [selectedLog, setSelectedLog] = useState<LogEntry | null>(null);

  const filteredLogs = useMemo(() => {
    let result = [...logs];
    if (searchTerm.trim()) {
      const q = searchTerm.toLowerCase();
      result = result.filter(
        (l) =>
          l.parcelId?.toLowerCase().includes(q) ||
          l.message?.toLowerCase().includes(q) ||
          l.exception?.toLowerCase().includes(q) ||
          l.traceId?.toLowerCase().includes(q)
      );
    }
    if (selectedTier !== 'All') {
      result = result.filter((l) => (l.tier || '').toLowerCase().includes(selectedTier.toLowerCase()));
    }
    result.sort((a, b) => {
      const ta = new Date(a.datetime).getTime() || 0;
      const tb = new Date(b.datetime).getTime() || 0;
      return sortOrder === 'asc' ? ta - tb : tb - ta;
    });
    return result;
  }, [logs, searchTerm, selectedTier, sortOrder]);

  const totalPages = Math.max(1, Math.ceil(filteredLogs.length / pageSize));
  const paginated = filteredLogs.slice((currentPage - 1) * pageSize, currentPage * pageSize);

  const levelBadge = (level?: string) => {
    const l = (level || '').toLowerCase();
    if (l.includes('err') || l.includes('fat')) return 'bg-red-500/20 text-red-300';
    if (l.includes('warn')) return 'bg-amber-500/20 text-amber-300';
    return 'bg-sky-500/20 text-sky-300';
  };

  return (
    <div className="max-w-7xl mx-auto space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="text-2xl font-bold text-white tracking-tight">Exception &amp; Telemetry Logs</h2>
          <p className="text-xs text-slate-400">
            Structured Serilog JSON telemetry with automatic secrets redaction ({filteredLogs.length} entries)
          </p>
        </div>
        <button
          onClick={() => refetch()}
          disabled={isFetching}
          className="inline-flex items-center gap-2 px-3.5 py-2 rounded-lg text-xs font-medium bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200 cursor-pointer"
        >
          <RefreshCw className={`w-3.5 h-3.5 ${isFetching ? 'animate-spin' : ''}`} />
          Refresh Logs
        </button>
      </div>

      {/* Filters */}
      <div className="bg-slate-900 border border-slate-800 rounded-xl p-4 grid grid-cols-1 md:grid-cols-4 gap-3">
        <div className="md:col-span-2 relative">
          <Search className="w-4 h-4 text-slate-500 absolute left-3 top-2.5" />
          <input
            type="text"
            placeholder="Search by Parcel ID, TraceId, Message, or Exception..."
            value={searchTerm}
            onChange={(e) => {
              setSearchTerm(e.target.value);
              setCurrentPage(1);
            }}
            className="w-full bg-slate-950 border border-slate-700 rounded-lg pl-9 pr-3 py-2 text-xs text-slate-100 focus:outline-none focus:border-indigo-500"
          />
        </div>

        <select
          value={selectedTier}
          onChange={(e) => {
            setSelectedTier(e.target.value);
            setCurrentPage(1);
          }}
          className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-slate-100 focus:outline-none focus:border-indigo-500"
        >
          <option value="All">All Component Layers</option>
          <option value="Business">Business Logic</option>
          <option value="Infrastructure">Infrastructure</option>
          <option value="Database">Database</option>
          <option value="Controllers">Controllers</option>
        </select>

        <div className="flex gap-2">
          <button
            onClick={() => setSortOrder('desc')}
            className={`flex-1 py-2 text-xs font-medium rounded-lg border cursor-pointer ${
              sortOrder === 'desc'
                ? 'bg-indigo-600 border-indigo-500 text-white'
                : 'bg-slate-950 border-slate-700 text-slate-300'
            }`}
          >
            Newest
          </button>
          <button
            onClick={() => setSortOrder('asc')}
            className={`flex-1 py-2 text-xs font-medium rounded-lg border cursor-pointer ${
              sortOrder === 'asc'
                ? 'bg-indigo-600 border-indigo-500 text-white'
                : 'bg-slate-950 border-slate-700 text-slate-300'
            }`}
          >
            Oldest
          </button>
        </div>
      </div>

      {/* Table */}
      <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead className="bg-slate-950/80 text-slate-400 uppercase text-[11px] border-b border-slate-800">
              <tr>
                <th className="px-4 py-3">Timestamp</th>
                <th className="px-4 py-3">Level</th>
                <th className="px-4 py-3">Layer</th>
                <th className="px-4 py-3">Parcel</th>
                <th className="px-4 py-3">Message / Exception</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800">
              {isLoading ? (
                <tr>
                  <td colSpan={5} className="px-4 py-8 text-center text-slate-400">
                    Loading logs...
                  </td>
                </tr>
              ) : paginated.length === 0 ? (
                <tr>
                  <td colSpan={5} className="px-4 py-8 text-center text-slate-500">
                    No matching log entries found.
                  </td>
                </tr>
              ) : (
                paginated.map((log, idx) => (
                  <tr
                    key={`${log.datetime}-${idx}`}
                    onClick={() => setSelectedLog(log)}
                    className="hover:bg-slate-800/50 cursor-pointer transition"
                  >
                    <td className="px-4 py-3 whitespace-nowrap font-mono text-slate-400">
                      {new Date(log.datetime).toLocaleString()}
                    </td>
                    <td className="px-4 py-3 whitespace-nowrap">
                      <span className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${levelBadge(log.level)}`}>
                        {log.level || 'Info'}
                      </span>
                    </td>
                    <td className="px-4 py-3 whitespace-nowrap text-slate-300">{log.tier || 'General'}</td>
                    <td className="px-4 py-3 whitespace-nowrap font-mono text-indigo-300">{log.parcelId || '—'}</td>
                    <td className="px-4 py-3 text-slate-200 max-w-md truncate">
                      {log.exception || log.message || '—'}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination */}
        <div className="px-4 py-3 border-t border-slate-800 flex items-center justify-between text-xs text-slate-400">
          <div className="flex items-center gap-2">
            <span>Rows:</span>
            <select
              value={pageSize}
              onChange={(e) => {
                setPageSize(Number(e.target.value));
                setCurrentPage(1);
              }}
              className="bg-slate-950 border border-slate-700 rounded px-2 py-1 text-xs text-slate-200"
            >
              {[10, 15, 25, 50].map((s) => (
                <option key={s} value={s}>
                  {s}
                </option>
              ))}
            </select>
          </div>
          <div className="flex items-center gap-2">
            <button
              disabled={currentPage <= 1}
              onClick={() => setCurrentPage((p) => p - 1)}
              className="px-2.5 py-1 rounded bg-slate-800 disabled:opacity-40 cursor-pointer"
            >
              Prev
            </button>
            <span>
              Page {currentPage} of {totalPages}
            </span>
            <button
              disabled={currentPage >= totalPages}
              onClick={() => setCurrentPage((p) => p + 1)}
              className="px-2.5 py-1 rounded bg-slate-800 disabled:opacity-40 cursor-pointer"
            >
              Next
            </button>
          </div>
        </div>
      </div>

      {/* Log Detail Modal */}
      {selectedLog && (
        <div className="fixed inset-0 bg-black/70 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-700 rounded-2xl max-w-2xl w-full p-6 space-y-4 shadow-2xl">
            <div className="flex items-center justify-between">
              <h3 className="text-base font-bold text-white">Log Entry Details</h3>
              <button onClick={() => setSelectedLog(null)} className="text-slate-400 hover:text-white cursor-pointer">
                <X className="w-5 h-5" />
              </button>
            </div>
            <div className="grid grid-cols-2 gap-3 text-xs">
              <div>
                <span className="text-slate-500">Timestamp:</span>
                <p className="font-mono text-slate-200">{selectedLog.datetime}</p>
              </div>
              <div>
                <span className="text-slate-500">Trace ID:</span>
                <p className="font-mono text-indigo-300">{selectedLog.traceId || '—'}</p>
              </div>
              <div>
                <span className="text-slate-500">Layer:</span>
                <p className="text-slate-200">{selectedLog.tier || '—'}</p>
              </div>
              <div>
                <span className="text-slate-500">Parcel ID:</span>
                <p className="font-mono text-slate-200">{selectedLog.parcelId || '—'}</p>
              </div>
            </div>
            {selectedLog.message && (
              <div>
                <span className="text-xs text-slate-500">Message</span>
                <pre className="mt-1 p-3 rounded-lg bg-slate-950 border border-slate-800 text-xs text-slate-200 whitespace-pre-wrap">
                  {selectedLog.message}
                </pre>
              </div>
            )}
            {selectedLog.exception && (
              <div>
                <span className="text-xs text-red-400">Exception</span>
                <pre className="mt-1 p-3 rounded-lg bg-red-950/30 border border-red-900/50 text-xs font-mono text-red-200 max-h-60 overflow-auto whitespace-pre-wrap">
                  {selectedLog.exception}
                </pre>
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
