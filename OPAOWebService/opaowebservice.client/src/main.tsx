import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';
import App from './App.tsx';
import SoapTesterPage from './pages/SoapTesterPage.tsx';

const isSoapTester = window.location.pathname.toLowerCase().startsWith('/soap-test');

createRoot(document.getElementById('root')!).render(
    <StrictMode>
        {isSoapTester ? <SoapTesterPage /> : <App />}
    </StrictMode>
);

/*import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
*/