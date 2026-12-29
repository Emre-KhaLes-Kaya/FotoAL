import React from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Camera, LogOut, User, Shield, LayoutDashboard, FolderHeart } from 'lucide-react';
import { useAuth } from '../context/AuthContext';

export const Navbar: React.FC = () => {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const isPhotographer = user?.roles.some(r => r === 'PhotographerOwner' || r === 'PhotographerStaff');
  const isAdmin = user?.roles.includes('PlatformAdmin');

  return (
    <header className="sticky top-0 z-40 border-b border-slate-200 bg-white/95 backdrop-blur">
      <div className="mx-auto flex h-16 max-w-7xl items-center justify-between px-4 sm:px-6 lg:px-8">
        <div className="flex items-center gap-8">
          <Link to="/" className="flex items-center gap-2 text-xl font-bold tracking-tight text-slate-900">
            <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-indigo-600 text-white shadow-sm">
              <Camera className="h-5 w-5" />
            </span>
            <span>Foto<span className="text-indigo-600">AL</span></span>
          </Link>
          <nav className="hidden md:flex items-center gap-6 text-sm font-medium text-slate-600">
            <Link to="/kesfet" className="hover:text-slate-900 transition-colors">Fotoğrafçı Bul</Link>
            <a href="/#nasil-calisir" className="hover:text-slate-900 transition-colors">Nasıl Çalışır?</a>
            <a href="/#fotograf-kasam" className="hover:text-slate-900 transition-colors">Fotoğraf Kasam</a>
          </nav>
        </div>

        <div className="flex items-center gap-3">
          {!user ? (
            <>
              <Link
                to="/giris"
                className="rounded-lg px-3.5 py-2 text-sm font-medium text-slate-700 hover:bg-slate-100 transition-colors"
              >
                Giriş Yap
              </Link>
              <Link
                to="/kayit"
                className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white shadow-sm hover:bg-indigo-700 transition-colors"
              >
                Kayıt Ol
              </Link>
            </>
          ) : (
            <div className="flex items-center gap-2">
              <Link
                to="/kasam"
                className="inline-flex items-center gap-1.5 rounded-lg bg-indigo-50 px-3 py-1.5 text-sm font-medium text-indigo-700 hover:bg-indigo-100 transition-colors"
              >
                <FolderHeart className="h-4 w-4" />
                <span className="hidden sm:inline">Fotoğraf Kasam</span>
              </Link>

              {isPhotographer && (
                <Link
                  to="/panel"
                  className="inline-flex items-center gap-1.5 rounded-lg bg-slate-100 px-3 py-1.5 text-sm font-medium text-slate-800 hover:bg-slate-200 transition-colors"
                >
                  <LayoutDashboard className="h-4 w-4" />
                  <span className="hidden sm:inline">Stüdyo Paneli</span>
                </Link>
              )}

              {isAdmin && (
                <Link
                  to="/admin"
                  className="inline-flex items-center gap-1.5 rounded-lg bg-amber-50 px-3 py-1.5 text-sm font-medium text-amber-800 hover:bg-amber-100 transition-colors"
                >
                  <Shield className="h-4 w-4" />
                  <span className="hidden sm:inline">Admin</span>
                </Link>
              )}

              <div className="hidden sm:flex items-center gap-1.5 pl-2 text-sm text-slate-600">
                <User className="h-4 w-4 text-slate-400" />
                <span>{user.firstName}</span>
              </div>

              <button
                onClick={() => { logout(); navigate('/'); }}
                title="Çıkış Yap"
                className="rounded-lg p-2 text-slate-500 hover:bg-slate-100 hover:text-slate-700 transition-colors"
              >
                <LogOut className="h-4 w-4" />
              </button>
            </div>
          )}
        </div>
      </div>
    </header>
  );
};
