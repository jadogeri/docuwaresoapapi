import { useState, useMemo, useEffect } from 'react';
import { LogEntry } from '../types/LogEntry';
import opaoSeal from '../assets/seal.jpg'

export default function ExceptionDashboard() {
    // State management vectors
    const [logs, setLogs] = useState<LogEntry[]>([]);
    const [isLoading, setIsLoading] = useState(true);
    const [errorMessage, setErrorMessage] = useState<string | null>(null);
    const [searchTerm, setSearchTerm] = useState('');
    const [selectedTier, setSelectedTier] = useState('All');
    const [sortOrder, setSortOrder] = useState('desc');
    const [pageSize, setPageSize] = useState(10);
    const [currentPage, setCurrentPage] = useState(1);
    const [selectedLog, setSelectedLog] = useState<LogEntry | null>(null);
    const [isSidebarDarkMode, setIsSidebarDarkMode] = useState(true); // Control theme across table and sidebar

    // FETCH INTEGRATION: Connect directly to LogController.cs
    useEffect(() => {
        async function fetchLogs() {
            try {
                setIsLoading(true);
                const response = await fetch('/api/Log/LogEntries');

                if (!response.ok) {
                    if (response.status === 401) throw new Error("Unauthorized session. Please login.");
                    throw new Error("Server returned code: " + response.status);
                }

                const data = await response.json();
                setLogs(Array.isArray(data) ? data : []);
                setErrorMessage(null);
            } catch (err: unknown) {
                if (err instanceof Error) {
                    console.error("Failed fetching system telemetry:", err);
                    setErrorMessage(err.message);
                }
            } finally {
                setIsLoading(false);
            }
        }

        fetchLogs();
    }, []);

    // Derived application data computation chains
    const filteredAndSortedLogs = useMemo(() => {
        let result = [...logs];

        // 1. Text Query Filtering
        if (searchTerm.trim() !== '') {
            const query = searchTerm.toLowerCase();
            result = result.filter(log =>
                (log.parcelId && log.parcelId.toLowerCase().includes(query)) ||
                (log.exception && log.exception.toLowerCase().includes(query))
            );
        }

        // 2. Structural Tier Segment Filtering
        if (selectedTier !== 'All') {
            result = result.filter(log => log.tier === selectedTier);
        }

        // 3. Chronological Date Sorting Matrix
        result.sort((a, b) => {
            const dateA = new Date(a.datetime).getTime();
            const dateB = new Date(b.datetime).getTime();
            return sortOrder === 'asc' ? dateA - dateB : dateB - dateA;
        });

        return result;
    }, [logs, searchTerm, selectedTier, sortOrder]);

    // Pagination calculation bounds
    const totalRecords = filteredAndSortedLogs.length;
    const totalPages = Math.ceil(totalRecords / pageSize) || 1;

    const paginatedLogs = useMemo(() => {
        const startIndex = (currentPage - 1) * pageSize;
        return filteredAndSortedLogs.slice(startIndex, startIndex + pageSize);
    }, [filteredAndSortedLogs, currentPage, pageSize]);

    const handleClearFilters = () => {
        setSearchTerm('');
        setSelectedTier('All');
        setSortOrder('desc');
        setCurrentPage(1);
    };

    const handleLogout = async () => {
        try {
            await fetch('/api/Auth/logout', { method: 'POST' });
            window.location.href = '/login';
        } catch {
            window.location.reload();
        }
    };

    return (
        <div className={`flex h-screen w-full font-sans overflow-hidden transition-colors duration-200 ${isSidebarDarkMode ? 'bg-slate-900 text-slate-100' : 'bg-slate-50 text-slate-800'}`}>

            {/* SIDEBAR FILTER PANEL - Fixed Width w-96 */}
            <aside className={`w-96 border-r p-6 flex flex-col justify-between hidden md:flex shrink-0 transition-colors duration-200 ${isSidebarDarkMode ? 'bg-slate-950 border-slate-800 text-slate-100' : 'bg-white border-slate-200 text-slate-800'}`}>
                <div className="space-y-6">
                    <div>
                        {/* OPAO Telemetry: Set to text-white for identical high contrast profile match */}
                        <h2 className={`text-xl font-bold tracking-tight flex items-center gap-2 ${isSidebarDarkMode ? 'text-white' : 'text-slate-900'}`}
                            style={{ color: isSidebarDarkMode ? 'white' : 'black' }}>
                            {/*<img src={opaoSeal} alt="OPAO Seal" style={{ width: '50px', height: '50px', display: 'block', borderRadius: '50%', objectFit: 'cover' }} />*/}
                            <img src={opaoSeal} alt="OPAO Seal" className="w-6 h-6 object-cover rounded-full aspect-square" /> OPAO Telemetry
                        </h2>
                        <p className={`text-xs mt-1 font-semibold ${isSidebarDarkMode ? 'text-white' : 'text-slate-500'}`}>
                            System Exception Diagnostics Panel
                        </p>
                    </div>

                    {/* Search Box Component Layout */}
                    <div className="space-y-2">
                        <label className={`text-xs font-semibold uppercase tracking-wider ${isSidebarDarkMode ? 'text-slate-400' : 'text-slate-500'}`}>Search Context</label>
                        <input
                            type="text"
                            placeholder="Search by Parcel ID or Exception..."
                            value={searchTerm}
                            onChange={(e) => { setSearchTerm(e.target.value); setCurrentPage(1); }}
                            className={`w-full border rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-indigo-500 transition ${isSidebarDarkMode ? 'bg-slate-900 border-slate-700 text-slate-100' : 'bg-slate-50 border-slate-300 text-slate-800'}`}
                        />
                    </div>

                    {/* Dropdown Filters Selector Layer */}
                    <div className="space-y-2">
                        <label className={`text-xs font-semibold uppercase tracking-wider ${isSidebarDarkMode ? 'text-slate-400' : 'text-slate-500'}`}>System Component Layer</label>
                        <select
                            value={selectedTier}
                            onChange={(e) => { setSelectedTier(e.target.value); setCurrentPage(1); }}
                            className={`w-full border rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-indigo-500 transition ${isSidebarDarkMode ? 'bg-slate-900 border-slate-700 text-slate-100' : 'bg-slate-50 border-slate-300 text-slate-800'}`}
                        >
                            <option value="All">All Layers</option>
                            <option value="Business Logic">Business Logic</option>
                            <option value="Infrastructure">Infrastructure</option>
                            <option value="Controllers">Controllers</option>
                        </select>
                    </div>

                    {/* Chronological Sorting Controls Container */}
                    <div className="space-y-2">
                        <label className={`text-xs font-semibold uppercase tracking-wider ${isSidebarDarkMode ? 'text-slate-400' : 'text-slate-500'}`}>Time Sequence Order</label>
                        <div className="flex gap-2">
                            <button
                                onClick={() => setSortOrder('desc')}
                                className={`flex-1 py-1.5 px-3 text-xs font-medium rounded-md border transition ${sortOrder === 'desc' ? 'bg-indigo-600 border-indigo-500 text-white' : isSidebarDarkMode ? 'bg-slate-900 border-slate-700 text-slate-300 hover:bg-slate-800' : 'bg-slate-100 border-slate-300 text-slate-600 hover:bg-slate-200'}`}
                            >
                                Newest First
                            </button>
                            <button
                                onClick={() => setSortOrder('asc')}
                                className={`flex-1 py-1.5 px-3 text-xs font-medium rounded-md border transition ${sortOrder === 'asc' ? 'bg-indigo-600 border-indigo-500 text-white' : isSidebarDarkMode ? 'bg-slate-900 border-slate-700 text-slate-300 hover:bg-slate-800' : 'bg-slate-100 border-slate-300 text-slate-600 hover:bg-slate-200'}`}
                            >
                                Oldest First
                            </button>
                        </div>
                    </div>

                    {/* Global Pipeline Filter Clear Command */}
                    <button
                        onClick={handleClearFilters}
                        className={`w-full border font-medium py-2 rounded-lg text-sm transition ${isSidebarDarkMode ? 'bg-slate-900 border-slate-800 hover:bg-slate-800 text-slate-300' : 'bg-slate-100 border-slate-200 hover:bg-slate-200 text-slate-700'}`}
                    >
                        Clear Active Filters
                    </button>
                </div>

                {/* BOTTOM TRAY CONTROLS FOR SYSTEM LOGOUT */}
                <div className={`pt-4 border-t ${isSidebarDarkMode ? 'border-slate-800' : 'border-slate-200'}`}>
                    <button
                        onClick={handleLogout}
                        className="w-full bg-rose-900 hover:bg-rose-800 text-white border border-rose-700 font-bold py-2.5 rounded-lg text-sm transition flex items-center justify-center gap-2 shadow-md"
                    >
                        <span>🚪</span> Sign Out Session
                    </button>
                </div>
            </aside>

            {/* PRIMARY WORKSPACE - FORCED TO FULL HORIZONTAL WIDTH */}
            <main className={`flex-1 flex flex-col min-w-0 w-full overflow-hidden transition-colors duration-200 ${isSidebarDarkMode ? 'bg-slate-900' : 'bg-slate-50'}`}>

                <header className={`px-8 py-4 flex items-center justify-between border-b shrink-0 transition-colors duration-200 ${isSidebarDarkMode ? 'bg-slate-950/40 border-slate-800/80' : 'bg-white border-slate-200 shadow-sm'}`}>
                    <div className="flex items-center gap-4">
                        {/* FIXED HEADING TEXT COLOR: Set to true text-white in dark mode to mirror the working description text */}
                        <h1 className={`text-xl font-extrabold tracking-tight transition-colors duration-200 ${isSidebarDarkMode ? 'text-white' : 'text-black'}`}
                            style={{ color: isSidebarDarkMode ? 'white' : 'black' }}>
                            Exception Diagnostic Center
                        </h1>
                        <span className="bg-rose-500/10 text-rose-500 text-xs px-2.5 py-0.5 rounded-full font-bold border border-rose-500/20">
                            {totalRecords} Active Logs Detected
                        </span>
                    </div>

                    <div className="flex items-center gap-4">
                        {/* Global theme toggle switch */}
                        <button
                            onClick={() => setIsSidebarDarkMode(!isSidebarDarkMode)}
                            className={`p-2 rounded-lg border text-sm transition-all shadow-sm flex items-center gap-1.5 font-medium ${isSidebarDarkMode ? 'bg-slate-800 border-slate-700 text-amber-400 hover:bg-slate-700' : 'bg-slate-100 border-slate-300 text-slate-700 hover:bg-slate-200'}`}
                            title="Toggle global application visualization theme profile"
                        >
                            {isSidebarDarkMode ? (
                                <><span>☀️</span> <span className="text-xs text-slate-200">Light Mode</span></>
                            ) : (
                                <><span>🌙</span> <span className="text-xs text-slate-700">Dark Mode</span></>
                            )}
                        </button>

                        <div className="flex items-center gap-2">
                            <span className={`text-xs font-medium ${isSidebarDarkMode ? 'text-slate-400' : 'text-slate-500'}`}>Rows to show:</span>
                            <select
                                value={pageSize}
                                onChange={(e) => { setPageSize(Number(e.target.value)); setCurrentPage(1); }}
                                className={`border rounded px-2 py-1 text-xs focus:outline-none focus:border-indigo-500 font-medium transition-colors ${isSidebarDarkMode ? 'bg-slate-950 border-slate-700 text-slate-100' : 'bg-white border-slate-300 text-slate-800'}`}
                            >
                                <option value={5}>5</option>
                                <option value={10}>10</option>
                                <option value={20}>20</option>
                                <option value={100}>100</option>
                            </select>
                        </div>
                    </div>
                </header>

                {/* DATA MANAGEMENT TABLE INTERACTIVE CONTENT REGION */}
                <div className="flex-1 overflow-y-auto p-8 w-full">
                    {isLoading ? (
                        <div className={`rounded-xl border shadow-2xl p-16 text-center font-medium transition-colors ${isSidebarDarkMode ? 'bg-slate-950 border-slate-800/80 text-slate-400' : 'bg-white border-slate-200 text-slate-500'}`}>
                            <div className="animate-spin inline-block w-8 h-8 border-4 border-indigo-500 border-t-transparent rounded-full mb-4"></div>
                            <p>Streaming log entries from filesystem containers...</p>
                        </div>
                    ) : errorMessage ? (
                        <div className={`rounded-xl border shadow-2xl p-12 text-center transition-colors ${isSidebarDarkMode ? 'bg-slate-950 border-rose-900/50 text-rose-400' : 'bg-white border-rose-200 text-rose-700'}`}>
                            <div className="text-3xl mb-2">⚠️</div>
                            <p className="font-bold">Failed to Synchronize Telemetry Logs</p>
                            <p className="text-xs text-rose-500 mt-1">{errorMessage}</p>
                        </div>
                    ) : (
                        /* Main Content Container reflecting light and dark themes */
                        <div className={`rounded-xl border shadow-2xl overflow-hidden w-full max-h-[72vh] flex flex-col transition-colors duration-200 ${isSidebarDarkMode ? 'bg-slate-950 border-slate-800/80' : 'bg-white border-slate-200'}`}>
                            <div className="overflow-auto w-full flex-1">
                                <table className="w-full text-left border-collapse min-w-full relative">

                                    {/* STICKY TABLE HEADERS WITH Z-INDEX CONSTRAINT */}
                                    <thead className="sticky top-0 z-10 shadow-sm">
                                        <tr className={`border-b text-xs font-bold uppercase tracking-wider transition-colors duration-200 ${isSidebarDarkMode ? 'bg-slate-900 text-slate-400 border-slate-800' : 'bg-slate-100 text-slate-600 border-slate-200'}`}>
                                            <th className="px-6 py-4">Timestamp (Local)</th>
                                            <th className="px-6 py-4">Parcel ID Target</th>
                                            <th className="px-6 py-4">Tier Architecture</th>
                                            <th className="px-6 py-4">Exception Class Signature</th>
                                            <th className="px-6 py-4 text-right">Actions Workflow</th>
                                        </tr>
                                    </thead>

                                    <tbody className={`divide-y transition-colors duration-200 ${isSidebarDarkMode ? 'divide-slate-800 text-slate-300' : 'divide-slate-200/80 text-slate-700'}`}>
                                        {paginatedLogs.length > 0 ? (
                                            paginatedLogs.map((log) => (
                                                <tr key={log.id} className={`transition-colors duration-150 ${isSidebarDarkMode ? 'hover:bg-slate-900/30' : 'hover:bg-slate-100/50'}`}>
                                                    <td className={`px-6 py-4 whitespace-nowrap font-mono text-xs ${isSidebarDarkMode ? 'text-slate-400' : 'text-slate-500'}`}>
                                                        {log.datetime ? new Date(log.datetime).toLocaleString() : 'N/A'}
                                                    </td>
                                                    <td className="px-6 py-4 whitespace-nowrap font-bold text-indigo-500 dark:text-indigo-400">
                                                        {log.parcelId || 'N/A'}
                                                    </td>
                                                    <td className="px-6 py-4 whitespace-nowrap">
                                                        <span className="bg-blue-500/10 text-blue-500 dark:text-blue-400 border border-blue-500/20 text-xs px-2.5 py-0.5 rounded font-bold">
                                                            {log.tier}
                                                        </span>
                                                    </td>
                                                    <td className="px-6 py-4 whitespace-nowrap font-bold text-rose-500 dark:text-rose-400">
                                                        {log.exception}
                                                    </td>
                                                    <td className="px-6 py-4 whitespace-nowrap text-right">
                                                        <button
                                                            onClick={() => setSelectedLog(log)}
                                                            className="bg-indigo-600 hover:bg-indigo-500 text-white text-xs font-bold px-3 py-1.5 rounded shadow transition"
                                                        >
                                                            View Diagnostic Details
                                                        </button>
                                                    </td>
                                                </tr>
                                            ))
                                        ) : (
                                            <tr>
                                                <td colSpan={5} className="px-6 py-16 text-center">
                                                    <div className="text-slate-500 text-3xl mb-2">📭</div>
                                                    <div className="text-sm font-bold text-slate-400">No telemetry log records found</div>
                                                    <p className="text-xs text-slate-500 mt-1">Adjust your filter options to track system processes.</p>
                                                </td>
                                            </tr>
                                        )}
                                    </tbody>
                                </table>
                            </div>

                            {/* PAGINATION PANEL FOOTER CONTROLS */}
                            {totalRecords > 0 && (
                                <div className={`border-t px-6 py-4 flex items-center justify-between text-xs font-semibold shrink-0 transition-colors duration-200 ${isSidebarDarkMode ? 'bg-slate-900/40 border-slate-800 text-slate-400' : 'bg-slate-50 border-slate-200 text-slate-500'}`}>
                                    <div>
                                        Showing <span className={`font-bold ${isSidebarDarkMode ? 'text-slate-200' : 'text-slate-800'}`}>{Math.min((currentPage - 1) * pageSize + 1, totalRecords)}</span> to{' '}
                                        <span className={`font-bold ${isSidebarDarkMode ? 'text-slate-200' : 'text-slate-800'}`}>{Math.min(currentPage * pageSize, totalRecords)}</span> of{' '}
                                        <span className={`font-bold ${isSidebarDarkMode ? 'text-slate-200' : 'text-slate-800'}`}>{totalRecords}</span> entries
                                    </div>
                                    <div className="flex gap-2">
                                        <button
                                            disabled={currentPage === 1}
                                            onClick={() => setCurrentPage(prev => prev - 1)}
                                            className={`border px-3 py-1.5 rounded disabled:opacity-40 transition font-bold ${isSidebarDarkMode ? 'border-slate-700 bg-slate-900 hover:bg-slate-800 text-slate-200 disabled:hover:bg-slate-900' : 'border-slate-300 bg-white hover:bg-slate-100 text-slate-700 disabled:hover:bg-white'}`}
                                        >
                                            Previous
                                        </button>
                                        <button
                                            disabled={currentPage === totalPages}
                                            onClick={() => setCurrentPage(prev => prev + 1)}
                                            className={`border px-3 py-1.5 rounded disabled:opacity-40 transition font-bold ${isSidebarDarkMode ? 'border-slate-700 bg-slate-900 hover:bg-slate-800 text-slate-200 disabled:hover:bg-slate-900' : 'border-slate-300 bg-white hover:bg-slate-100 text-slate-700 disabled:hover:bg-white'}`}
                                        >
                                            Next
                                        </button>
                                    </div>
                                </div>
                            )}
                        </div>
                    )}
                </div>
            </main>

            {/* DETAILED MODAL DIAGNOSTIC INTERFACE LAYER */}
            {selectedLog && (
                <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4 z-50">
                    <div className="bg-slate-900 border border-slate-800 w-full max-w-4xl rounded-xl shadow-2xl overflow-hidden flex flex-col max-h-[85vh] text-slate-100">
                        <div className="bg-slate-950 p-6 border-b border-slate-800 flex items-start justify-between">
                            <div>
                                <div className="flex items-center gap-3">
                                    <span className="bg-rose-500/10 text-rose-400 border border-rose-500/20 text-xs px-2.5 py-0.5 rounded-md font-bold uppercase">
                                        CRITICAL EXCEPTION
                                    </span>
                                    <h3 className="text-lg font-bold text-white">{selectedLog.exception}</h3>
                                </div>
                                <p className="text-xs text-slate-400 mt-2 font-mono">
                                    Parcel Identifier ID: <span className="text-indigo-400">{selectedLog.parcelId || 'N/A'}</span> | Log Entry Vector ID: {selectedLog.id}
                                </p>
                            </div>
                            <button onClick={() => setSelectedLog(null)} className="text-slate-400 hover:text-white bg-slate-900 border border-slate-800 p-1.5 rounded-lg text-sm transition">✕</button>
                        </div>
                        <div className="p-6 overflow-y-auto space-y-4">
                            <div className="bg-slate-950 border-l-4 border-rose-500 p-4 rounded-r-lg">
                                <span className="text-xs font-bold uppercase tracking-wider text-slate-400 block mb-1">Message Summary Description</span>
                                <p className="text-sm text-slate-200">{selectedLog.description}</p>
                            </div>
                            <div className="space-y-1.5">
                                <span className="text-xs font-bold uppercase tracking-wider text-slate-400 block">Cryptographic Assembly Stack Trace Diagnostics</span>
                                <div className="bg-slate-950 border border-slate-800 rounded-lg p-4 overflow-x-auto">
                                    <pre className="text-xs font-mono text-rose-300/90 leading-relaxed whitespace-pre-wrap">{selectedLog.stacktrace || 'No native stack trace data captured.'}</pre>
                                </div>
                            </div>
                        </div>
                        <div className="bg-slate-950/40 p-4 border-t border-slate-800 text-right">
                            <button onClick={() => setSelectedLog(null)} className="bg-slate-800 hover:bg-slate-700 border border-slate-700 text-slate-200 text-xs font-medium px-4 py-2 rounded-lg transition">Dismiss Diagnostics Window</button>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}
