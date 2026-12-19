import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Lock, Mail, ShieldCheck } from 'lucide-react';
import opaoSeal from '../assets/seal.jpg';
import { authApiSlice, useLoginMutation } from '../redux/api/auth/authApiSlice';
import { getErrorMessage } from '../utils/errorHelpers';
import { useAppDispatch } from '../redux/hooks';

export const LoginPage: React.FC = () => {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [rememberMe, setRememberMe] = useState(false);
  const [errorMessage, setErrorMessage] = useState('');

  const navigate = useNavigate();
  const [login, { isLoading }] = useLoginMutation();
  const dispatch = useAppDispatch();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMessage('');

    if (!email || !password) {
      setErrorMessage('Please enter both email and password.');
      return;
    }

    try {
      const result = await login({ email, password, rememberMe }).unwrap();
      if (result.token) {
        sessionStorage.setItem('opao_bearer_token', result.token);
      }
      dispatch(authApiSlice.util.invalidateTags(['Auth']));
      navigate('/dashboard');
    } catch (err: unknown) {
      setErrorMessage(getErrorMessage(err, 'Invalid email or password.'));
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-950 px-4 py-12">
      <div className="max-w-md w-full bg-slate-900 border border-slate-800 rounded-2xl shadow-2xl p-8 space-y-6">
        <div className="text-center space-y-2">
          <img
            src={opaoSeal}
            alt="Orleans Parish Assessor's Office Seal"
            className="w-16 h-16 rounded-full mx-auto object-cover ring-2 ring-indigo-500/60"
          />
          <h1 className="text-2xl font-bold text-white tracking-tight">OPAOWebService v2.0</h1>
          <p className="text-xs text-slate-400">
            Orleans Parish Assessor&apos;s Office • SOAP &amp; REST Control Portal
          </p>
        </div>

        {errorMessage && (
          <div className="bg-red-950/60 border border-red-700/60 text-red-200 px-4 py-3 rounded-lg text-xs">
            {errorMessage}
          </div>
        )}

        <form className="space-y-4" onSubmit={handleSubmit}>
          <div>
            <label htmlFor="email" className="block text-xs font-medium text-slate-300 mb-1.5">
              Email Address
            </label>
            <div className="relative">
              <Mail className="w-4 h-4 text-slate-500 absolute left-3 top-2.5" />
              <input
                id="email"
                type="email"
                autoComplete="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="root@opao.local"
                className="w-full bg-slate-950 border border-slate-700 rounded-lg pl-9 pr-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
              />
            </div>
          </div>

          <div>
            <div className="flex items-center justify-between mb-1.5">
              <label htmlFor="password" className="block text-xs font-medium text-slate-300">
                Password
              </label>
              <Link to="/reset-password" className="text-xs font-medium text-indigo-400 hover:text-indigo-300">
                Reset Password?
              </Link>
            </div>
            <div className="relative">
              <Lock className="w-4 h-4 text-slate-500 absolute left-3 top-2.5" />
              <input
                id="password"
                type="password"
                autoComplete="current-password"
                required
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="••••••••"
                className="w-full bg-slate-950 border border-slate-700 rounded-lg pl-9 pr-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
              />
            </div>
          </div>

          <div className="flex items-center">
            <input
              id="remember-me"
              type="checkbox"
              checked={rememberMe}
              onChange={(e) => setRememberMe(e.target.checked)}
              className="h-4 w-4 rounded border-slate-700 bg-slate-950 text-indigo-600 focus:ring-indigo-500 cursor-pointer"
            />
            <label htmlFor="remember-me" className="ml-2 text-xs text-slate-300 cursor-pointer select-none">
              Keep me signed in for 7 days
            </label>
          </div>

          <button
            type="submit"
            disabled={isLoading}
            className="w-full flex items-center justify-center gap-2 py-2.5 px-4 rounded-lg text-sm font-semibold text-white bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 transition cursor-pointer"
          >
            <ShieldCheck className="w-4 h-4" />
            {isLoading ? 'Signing in...' : 'Sign In'}
          </button>
        </form>
      </div>
    </div>
  );
};
