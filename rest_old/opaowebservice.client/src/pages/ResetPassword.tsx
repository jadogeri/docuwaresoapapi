import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useResetPasswordMutation } from '../redux/api/auth/authApiSlice';
import { getErrorMessage } from '../utils/errorHelpers'; // ✅ Added safe error utility
import type { ResetPasswordRequest } from '../types/authTypes';

export const ResetPasswordPage: React.FC = () => {
    const [email, setEmail] = useState('');
    const [newPassword, setNewPassword] = useState('');
    const [oldSecurityKey, setOldSecurityKey] = useState('');
    const [newSecurityKey, setNewSecurityKey] = useState('');

    const [feedback, setFeedback] = useState({ type: '', message: '' });

    const navigate = useNavigate();
    const [resetPassword, { isLoading }] = useResetPasswordMutation();

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setFeedback({ type: '', message: '' });

        if (!email || !newPassword || !oldSecurityKey || !newSecurityKey) {
            setFeedback({ type: 'error', message: 'Please fill in Email, New Password, and Security Key.' });
            return;
        }

        try {
            const payload: ResetPasswordRequest = {
                email: email,
                newPassword: newPassword,
                oldSecurityKey: oldSecurityKey,
                newSecurityKey: newSecurityKey
            };

            await resetPassword(payload).unwrap();
            setFeedback({ type: 'success', message: 'Password updated successfully! Redirecting...' });

            setTimeout(() => {
                navigate('/login');
            }, 2500);
        } catch (err: unknown) {
            setFeedback({
                type: 'error',
                // ✅ FIX: Replaced untyped err usage with your safe error utility to pass ESLint
                message: getErrorMessage(err, 'Failed to reset password. Verify your details and Security Key.')
            });
        }
    };

    return (
        <div className="min-h-screen flex items-center justify-center bg-gray-50 px-4 sm:px-6 lg:px-8">
            <div className="max-w-md w-full space-y-8 bg-white p-8 rounded-xl shadow-md border border-gray-100">
                <div>
                    <h2 className="text-center text-3xl font-extrabold text-gray-900 tracking-tight">
                        Reset Password
                    </h2>
                    <p className="mt-2 text-center text-sm text-gray-600">
                        Remembered your password?{' '}
                        <Link to="/login" className="font-medium text-blue-600 hover:text-blue-500 transition-colors">
                            Sign in
                        </Link>
                    </p>
                </div>

                {feedback.message && (
                    <div className={`border-l-4 p-4 rounded text-sm ${feedback.type === 'success'
                            ? 'bg-green-50 border-green-400 text-green-700'
                            : 'bg-red-50 border-red-400 text-red-700'
                        }`}>
                        {feedback.message}
                    </div>
                )}

                <form className="mt-8 space-y-4" onSubmit={handleSubmit}>
                    <div>
                        <label htmlFor="email" className="block text-sm font-medium text-gray-700">Account Email</label>
                        <input
                            id="email"
                            type="email"
                            required
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            className="mt-1 block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-blue-500 focus:border-blue-500 sm:text-sm"
                            placeholder="you@example.com"
                        />
                    </div>

                    <div>
                        <label htmlFor="newPassword" className="block text-sm font-medium text-gray-700">
                            New Password 
                        </label>
                        <input
                            id="newPassword"
                            type="password"
                            required
                            value={newPassword}
                            onChange={(e) => setNewPassword(e.target.value)}
                            className="mt-1 block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-blue-500 focus:border-blue-500 sm:text-sm"
                            placeholder="••••••••"
                        />
                    </div>

                    <div>
                        <label htmlFor="oldSecurityKey" className="block text-sm font-medium text-gray-700">Old Security Key</label>
                        <input
                            id="oldSecurityKey"
                            type="password"
                            required
                            value={oldSecurityKey}
                            onChange={(e) => setOldSecurityKey(e.target.value)}
                            className="mt-1 block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-blue-500 focus:border-blue-500 sm:text-sm"
                            placeholder="Enter your current security string"
                        />
                    </div>

                    <div>
                        <label htmlFor="newSecurityKey" className="block text-sm font-medium text-gray-700">New Security Key</label>
                        <input
                            id="newSecurityKey"
                            type="text"
                            required
                            value={newSecurityKey}
                            onChange={(e) => setNewSecurityKey(e.target.value)}
                            className="mt-1 block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-blue-500 focus:border-blue-500 sm:text-sm"
                            placeholder="Enter your new security string"
                        />
                    </div>

                    <div className="pt-2">
                        <button
                            type="submit"
                            disabled={isLoading}
                            className="w-full flex justify-center py-2 px-4 border border-transparent text-sm font-medium rounded-md text-white bg-blue-600 hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-blue-500 disabled:opacity-50 transition-colors"
                        >
                            {isLoading ? 'Updating password...' : 'Update Password'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};
