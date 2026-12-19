import React, { useState } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import {
  Activity,
  Bell,
  Code2,
  FileSearch,
  KeyRound,
  LayoutDashboard,
  LogOut,
  Menu,
  ShieldCheck,
  Users,
  Wifi,
  WifiOff,
  X,
} from 'lucide-react';
import opaoSeal from '../assets/seal.jpg';
import { useCurrentUserQuery, useLogoutMutation } from '../redux/api/auth/authApiSlice';
import { useSignalRNotifications } from '../hooks/useSignalRNotifications';
import { useAppDispatch } from '../redux/hooks';
import { apiSlice } from '../redux/api/apiSlice';

export const AppShell: React.FC = () => {
  const { data: session } = useCurrentUserQuery();
  const [logout] = useLogoutMutation();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();

  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [notifOpen, setNotifOpen] = useState(false);

  const user = session?.user;
  const isRoot = user?.role?.toLowerCase() === 'root';
  const { notifications, connected, clearNotifications } = useSignalRNotifications(!!user);

  const handleLogout = async () => {
    try {
      await logout().unwrap();
    } catch {
      // ignore
    } finally {
      sessionStorage.removeItem('opao_bearer_token');
      dispatch(apiSlice.util.resetApiState());
      navigate('/login');
    }
  };

  const navItems = [
    { to: '/dashboard', label: 'Overview', icon: LayoutDashboard },
    { to: '/soap-tester', label: 'SOAP WSDL Tester', icon: Code2 },
    { to: '/logs', label: 'Exception Logs', icon: Activity },
    { to: '/audit', label: 'Audit Trail', icon: FileSearch },
    ...(isRoot ? [{ to: '/admin/users', label: 'Users & Roles', icon: Users }] : []),
    { to: '/account', label: 'Account Security', icon: KeyRound },
  ];

  const roleBadgeColor = (role?: string) => {
    switch (role?.toLowerCase()) {
      case 'root':
        return 'bg-amber-500/20 text-amber-300 border-amber-500/40';
      case 'assessoradmin':
        return 'bg-indigo-500/20 text-indigo-300 border-indigo-500/40';
      case 'assessor':
        return 'bg-emerald-500/20 text-emerald-300 border-emerald-500/40';
      default:
        return 'bg-slate-700/60 text-slate-300 border-slate-600';
    }
  };

  return (
    <div className="flex h-screen w-full bg-slate-950 text-slate-100 overflow-hidden">
      {/* Desktop Sidebar */}
      <aside className="hidden lg:flex w-68 flex-col bg-slate-900 border-r border-slate-800 shrink-0">
        <div className="p-5 border-b border-slate-800 flex items-center gap-3">
          <img
            src={opaoSeal}
            alt="OPAO Seal"
            className="w-10 h-10 rounded-full object-cover ring-2 ring-indigo-500/50"
          />
          <div className="min-w-0">
            <h1 className="text-sm font-bold tracking-tight text-white truncate">OPAOWebService</h1>
            <p className="text-[11px] text-slate-400">Orleans Parish Assessor • v2.0.0</p>
          </div>
        </div>

        <nav className="flex-1 p-3 space-y-1 overflow-y-auto">
          {navItems.map(({ to, label, icon: Icon }) => (
            <NavLink
              key={to}
              to={to}
              className={({ isActive }) =>
                `flex items-center gap-3 px-3.5 py-2.5 rounded-lg text-sm font-medium transition-all ${
                  isActive
                    ? 'bg-indigo-600 text-white shadow-sm shadow-indigo-900/40'
                    : 'text-slate-300 hover:bg-slate-800/80 hover:text-white'
                }`
              }
            >
              <Icon className="w-4 h-4 shrink-0" />
              <span>{label}</span>
            </NavLink>
          ))}
        </nav>

        <div className="p-4 border-t border-slate-800 space-y-3">
          <div className="flex items-center justify-between text-xs px-1">
            <span className="text-slate-400">SignalR Live Feed</span>
            <span className={`inline-flex items-center gap-1 font-medium ${connected ? 'text-emerald-400' : 'text-slate-500'}`}>
              {connected ? <Wifi className="w-3.5 h-3.5" /> : <WifiOff className="w-3.5 h-3.5" />}
              {connected ? 'Connected' : 'Offline'}
            </span>
          </div>

          <div className="p-3 rounded-lg bg-slate-950/70 border border-slate-800">
            <div className="flex items-center justify-between gap-2">
              <span className="text-xs font-semibold text-white truncate">{user?.username || 'User'}</span>
              <span className={`text-[10px] px-2 py-0.5 rounded-full border font-semibold ${roleBadgeColor(user?.role)}`}>
                {user?.role || 'Viewer'}
              </span>
            </div>
            <p className="text-[11px] text-slate-400 truncate mt-1">{user?.email}</p>
          </div>

          <button
            onClick={handleLogout}
            className="w-full flex items-center justify-center gap-2 px-3 py-2 rounded-lg text-xs font-semibold bg-slate-800 hover:bg-red-600/90 text-slate-200 hover:text-white transition cursor-pointer"
          >
            <LogOut className="w-3.5 h-3.5" />
            Sign Out
          </button>
        </div>
      </aside>

      {/* Main Column */}
      <div className="flex-1 flex flex-col min-w-0 overflow-hidden">
        {/* Top Header */}
        <header className="h-14 bg-slate-900/90 backdrop-blur border-b border-slate-800 px-4 lg:px-6 flex items-center justify-between shrink-0">
          <div className="flex items-center gap-3">
            <button
              onClick={() => setMobileMenuOpen(!mobileMenuOpen)}
              className="lg:hidden p-2 rounded-lg text-slate-300 hover:bg-slate-800"
              aria-label="Toggle Menu"
            >
              {mobileMenuOpen ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
            </button>
            <div className="flex items-center gap-2 text-xs text-slate-400">
              <ShieldCheck className="w-4 h-4 text-emerald-400" />
              <span className="hidden sm:inline">JWT Bearer Protected • CoreWCF + REST v2.0.0</span>
            </div>
          </div>

          <div className="flex items-center gap-3 relative">
            <button
              onClick={() => setNotifOpen(!notifOpen)}
              className="relative p-2 rounded-lg text-slate-300 hover:bg-slate-800 hover:text-white transition cursor-pointer"
              title="Real-time Notifications"
            >
              <Bell className="w-4 h-4" />
              {notifications.length > 0 && (
                <span className="absolute top-1 right-1 w-2 h-2 rounded-full bg-indigo-500 ring-2 ring-slate-900" />
              )}
            </button>

            {notifOpen && (
              <div className="absolute right-0 top-12 w-80 sm:w-96 bg-slate-900 border border-slate-700 rounded-xl shadow-2xl z-50 overflow-hidden">
                <div className="px-4 py-3 border-b border-slate-800 flex items-center justify-between">
                  <span className="text-xs font-semibold text-white">Live Events ({notifications.length})</span>
                  {notifications.length > 0 && (
                    <button
                      onClick={clearNotifications}
                      className="text-[11px] text-indigo-400 hover:text-indigo-300 cursor-pointer"
                    >
                      Clear
                    </button>
                  )}
                </div>
                <div className="max-h-72 overflow-y-auto divide-y divide-slate-800">
                  {notifications.length === 0 ? (
                    <p className="p-4 text-xs text-slate-400 text-center">No live SignalR events yet.</p>
                  ) : (
                    notifications.map((n, idx) => (
                      <div key={`${n.id}-${idx}`} className="p-3 text-xs hover:bg-slate-800/50">
                        <div className="flex items-center justify-between gap-2">
                          <span className="font-semibold text-slate-200">{n.action}</span>
                          <span
                            className={`px-1.5 py-0.5 rounded text-[10px] font-semibold ${
                              n.status === 'SUCCESS'
                                ? 'bg-emerald-500/20 text-emerald-300'
                                : 'bg-red-500/20 text-red-300'
                            }`}
                          >
                            {n.status}
                          </span>
                        </div>
                        <p className="text-slate-400 mt-1">{n.message}</p>
                        <p className="text-[10px] text-slate-500 mt-1">
                          {n.actor} • {new Date(n.timestamp).toLocaleTimeString()}
                        </p>
                      </div>
                    ))
                  )}
                </div>
              </div>
            )}
          </div>
        </header>

        {/* Mobile Drawer */}
        {mobileMenuOpen && (
          <div className="lg:hidden bg-slate-900 border-b border-slate-800 p-3 space-y-1">
            {navItems.map(({ to, label, icon: Icon }) => (
              <NavLink
                key={to}
                to={to}
                onClick={() => setMobileMenuOpen(false)}
                className={({ isActive }) =>
                  `flex items-center gap-3 px-3 py-2 rounded-lg text-sm font-medium ${
                    isActive ? 'bg-indigo-600 text-white' : 'text-slate-300 hover:bg-slate-800'
                  }`
                }
              >
                <Icon className="w-4 h-4" />
                <span>{label}</span>
              </NavLink>
            ))}
            <button
              onClick={handleLogout}
              className="w-full flex items-center gap-3 px-3 py-2 rounded-lg text-sm font-medium text-red-400 hover:bg-slate-800"
            >
              <LogOut className="w-4 h-4" />
              Sign Out
            </button>
          </div>
        )}

        {/* Content Viewport */}
        <main className="flex-1 overflow-y-auto p-4 lg:p-6 bg-slate-950">
          <Outlet />
        </main>
      </div>
    </div>
  );
};
