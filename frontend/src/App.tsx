import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { AuthProvider } from './context/AuthContext';
import { Navbar } from './components/Navbar';
import { HomePage } from './pages/HomePage';
import { ExplorePage } from './pages/ExplorePage';
import { StorePage } from './pages/StorePage';
import { AuthPage } from './pages/AuthPage';
import { VaultPage } from './pages/VaultPage';
import { PhotographerDashboard } from './pages/PhotographerDashboard';
import { AdminDashboard } from './pages/AdminDashboard';

export function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <div className="min-h-screen bg-slate-50 text-slate-900">
          <Navbar />
          <Routes>
            <Route path="/" element={<HomePage />} />
            <Route path="/kesfet" element={<ExplorePage />} />
            <Route path="/fotografci/:slug" element={<StorePage />} />
            <Route path="/giris" element={<AuthPage mode="login" />} />
            <Route path="/kayit" element={<AuthPage mode="register" />} />
            <Route path="/kasam" element={<VaultPage />} />
            <Route path="/panel" element={<PhotographerDashboard />} />
            <Route path="/admin" element={<AdminDashboard />} />
          </Routes>
        </div>
      </BrowserRouter>
    </AuthProvider>
  );
}

export default App;
