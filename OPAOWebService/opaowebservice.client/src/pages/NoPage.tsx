import React from 'react';
import { Link } from 'react-router-dom';

export default function NoPage() {
  return (
    <div className="min-h-screen flex flex-col items-center justify-center bg-slate-950 text-slate-100 p-6 text-center space-y-4">
      <h1 className="text-6xl font-extrabold text-indigo-500">404</h1>
      <p className="text-lg font-semibold">Page Not Found</p>
      <p className="text-xs text-slate-400 max-w-sm">
        The requested route does not exist in OPAOWebService v2.0.0.
      </p>
      <Link
        to="/dashboard"
        className="px-4 py-2 rounded-lg text-xs font-semibold bg-indigo-600 hover:bg-indigo-500 text-white"
      >
        Return to Dashboard
      </Link>
    </div>
  );
}
