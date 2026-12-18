import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { authApiSlice, useLoginMutation } from '../redux/api/auth/authApiSlice';
import { getErrorMessage } from '../utils/errorHelpers'; // Reusable error utility
import type { LoginRequest } from '../types/authTypes';
import { useAppDispatch } from '../redux/hooks';

export const LoginPage: React.FC = () => {
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [rememberMe, setRememberMe] = useState(false); // Added state tracking
    const [errorMessage, setErrorMessage] = useState('');

    const navigate = useNavigate();
    const [login, { isLoading }] = useLoginMutation();
    const dispatch = useAppDispatch(); // Make sure you have your typed dispatch imported

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setErrorMessage('');

        if (!email || !password) {
            setErrorMessage('Please fill in all fields.');
            return;
        }

        try {
            const payload: LoginRequest = { email, password, rememberMe };

            // 1. Submit the credentials to your ASP.NET Core API
            await login(payload).unwrap();

            // 2. FORCE RTK QUERY TO IMMEDIATELY RE-CHECK SESSION STATUS
            // This instantly hits your [HttpGet("current")] backend endpoint
            dispatch(authApiSlice.util.invalidateTags(['Auth']));

            // 3. Navigate directly to your protected endpoint route layout
            navigate('/logs');
        } catch (err: unknown) {
            setErrorMessage(getErrorMessage(err, 'Invalid email or password.'));
        }
    };


    return (
        <div className="min-h-screen flex items-center justify-center bg-gray-50 px-4 sm:px-6 lg:px-8">
            <div className="max-w-md w-full space-y-8 bg-white p-8 rounded-xl shadow-md border border-gray-100">
                <div>
                    <h2 className="text-center text-3xl font-extrabold text-gray-900 tracking-tight">
                        Sign in to your account
                    </h2>
                </div>

                {errorMessage && (
                    <div className="bg-red-50 border-l-4 border-red-400 p-4 rounded text-sm text-red-700">
                        {errorMessage}
                    </div>
                )}

                <form className="mt-8 space-y-6" onSubmit={handleSubmit}>
                    <div className="space-y-4">
                        <div>
                            <div className="flex items-center justify-between">
                                <label htmlFor="email-address" className="block text-sm font-medium text-gray-700">
                                    Email address
                                </label>
                            </div>
                            <input
                                id="email-address"
                                type="email"
                                autoComplete="email"
                                required
                                value={email}
                                onChange={(e) => setEmail(e.target.value)}
                                className="mt-1 block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-blue-500 focus:border-blue-500 sm:text-sm"
                                placeholder="you@example.com"
                            />
                        </div>
                        <div>
                            <div className="flex items-center justify-between">
                                <label htmlFor="password" className="block text-sm font-medium text-gray-700">
                                    Password
                                </label>
                                <Link to="/reset-password" className="text-sm font-medium text-blue-600 hover:text-blue-500">
                                    Forgot password?
                                </Link>
                            </div>
                            <input
                                id="password"
                                type="password"
                                autoComplete="current-password"
                                required
                                value={password}
                                onChange={(e) => setPassword(e.target.value)}
                                className="mt-1 block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-blue-500 focus:border-blue-500 sm:text-sm"
                                placeholder="••••••••"
                            />
                        </div>
                    </div>

                    {/* ADDED: Remember Me Checkbox Row */}
                    <div className="flex items-center">
                        <input
                            id="remember-me"
                            name="remember-me"
                            type="checkbox"
                            checked={rememberMe}
                            onChange={(e) => setRememberMe(e.target.checked)}
                            className="h-4 w-4 text-blue-600 focus:ring-blue-500 border-gray-300 rounded transition-colors cursor-pointer"
                        />
                        <label htmlFor="remember-me" className="ml-2 block text-sm text-gray-900 cursor-pointer select-none">
                            Remember me on this device
                        </label>
                    </div>

                    <div>
                        <button
                            type="submit"
                            disabled={isLoading}
                            className="group relative w-full flex justify-center py-2 px-4 border border-transparent text-sm font-medium rounded-md text-white bg-blue-600 hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-blue-500 disabled:opacity-50 transition-colors"
                        >
                            {isLoading ? 'Signing in...' : 'Sign in'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};
