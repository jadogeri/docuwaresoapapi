import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { KeyRound } from 'lucide-react';
import opaoSeal from '../assets/seal.jpg';
import { useResetPasswordMutation } from '../redux/api/auth/authApiSlice';
import { getErrorMessage } from '../utils/errorHelpers';

export const ResetPasswordPage: React.FC = () => {
  const [email, setEmail] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [oldSecurityKey, setOldSecurityKey] = useState('');
  const [newSecurityKey, setNewSecurityKey] = useState('');
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err' | ''; message: string }>({
    type: '',
    message: '',
  });

  const navigate = useNavigate();
  const [resetPassword, { isLoading }] = useResetPasswordMutation();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback({ type: '', message: '' });

    try {
      await resetPassword({
        email,
        oldSecurityKey,
        newPassword,
        newSecurityKey,
      }).unwrap();

      setFeedback({
        type: 'ok',
        message: 'Password and security key updated successfully! Redirecting to login...',
      });
      setTimeout(() => navigate('/login'), 2000);
    } catch (err: unknown) {
      setFeedback({
        type: 'err',
        message: getErrorMessage(err, 'Failed to reset password. Verify your email and current security key.'),
      });
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-950 px-4 py-12">
      <div className="max-w-md w-full bg-slate-900 border border-slate-800 rounded-2xl shadow-2xl p-8 space-y-6">
        <div className="text-center space-y-2">
          <img
            src={opaoSeal}
            alt="OPAO Seal"
            className="w-14 h-14 rounded-full mx-auto object-cover ring-2 ring-indigo-500/60"
          />
          <h1 className="text-2xl font-bold text-white tracking-tight">Reset Password</h1>
          <p className="text-xs text-slate-400">
            Verify your account security key to rotate your password.{' '}
            <Link to="/login" className="text-indigo-400 hover:text-indigo-300 font-medium">
              Back to Sign In
            </Link>
          </p>
        </div>

        {feedback.message && (
          <div
            className={`px-4 py-3 rounded-lg text-xs border ${
              feedback.type === 'ok'
                ? 'bg-emerald-950/60 border-emerald-700/60 text-emerald-200'
                : 'bg-red-950/60 border-red-700/60 text-red-200'
            }`}
          >
            {feedback.message}
          </div>
        )}

        <form className="space-y-4" onSubmit={handleSubmit}>
          <div>
            <label className="block text-xs font-medium text-slate-300 mb-1">Account Email</label>
            <input
              type="email"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="user@opao.local"
              className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
            />
          </div>

          <div>
            <label className="block text-xs font-medium text-slate-300 mb-1">Current Security Key</label>
            <input
              type="password"
              required
              value={oldSecurityKey}
              onChange={(e) => setOldSecurityKey(e.target.value)}
              placeholder="Enter current security key"
              className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
            />
          </div>

          <div>
            <label className="block text-xs font-medium text-slate-300 mb-1">New Password (min 8 chars)</label>
            <input
              type="password"
              required
              minLength={8}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              placeholder="••••••••"
              className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
            />
          </div>

          <div>
            <label className="block text-xs font-medium text-slate-300 mb-1">New Security Key</label>
            <input
              type="text"
              required
              minLength={4}
              value={newSecurityKey}
              onChange={(e) => setNewSecurityKey(e.target.value)}
              placeholder="Enter new security key"
              className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
            />
          </div>

          <button
            type="submit"
            disabled={isLoading}
            className="w-full flex items-center justify-center gap-2 py-2.5 px-4 rounded-lg text-sm font-semibold text-white bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 transition cursor-pointer"
          >
            <KeyRound className="w-4 h-4" />
            {isLoading ? 'Updating...' : 'Update Password'}
          </button>
        </form>
      </div>
    </div>
  );
};
