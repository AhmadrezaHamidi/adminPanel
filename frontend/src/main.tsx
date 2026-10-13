import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import { App } from './App';
import { createHttpPanelApi } from './api/HttpPanelApi';
import { createMockBackend } from './mock/MockPanelApi';
import './styles.css';

// VITE_API_MODE=real ← سرویس‌های واقعی (npm run dev:real)؛ در غیر این صورت بک‌اند شبیه‌سازی‌شده.
const api = import.meta.env.VITE_API_MODE === 'real' ? createHttpPanelApi() : createMockBackend({ persist: true }).api;

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <App api={api} />
    </BrowserRouter>
  </StrictMode>,
);
