import React from 'react';
import ReactDOM from 'react-dom/client';
import { Provider } from 'react-redux';
import App from './App';
import './index.css'; // Your tailwind styles
import { store } from './redux/store';

ReactDOM.createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
        {/* MANDATORY: This provides the Redux context to your entire app, including LoginPage */}
        <Provider store={store}>
            <App />
        </Provider>
    </React.StrictMode>
);
