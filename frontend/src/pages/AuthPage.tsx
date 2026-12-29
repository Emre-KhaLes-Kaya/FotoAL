import React, { useState } from 'react';
import { useNavigate, useSearchParams, Link } from 'react-router-dom';
import { Camera } from 'lucide-react';
import { useAuth } from '../context/AuthContext';

export const AuthPage: React.FC<{ mode: 'login' | 'register' }> = ({ mode }) => {
  const { login, register } = useAuth();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();

  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [email, setEmail] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState(searchParams.get('role') === 'PhotographerOwner' ? 'PhotographerOwner' : 'Customer');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      if (mode === 'login') {
        await login(email, password);
      } else {
        await register({ firstName, lastName, email, phoneNumber, password, role });
      }
      navigate(role === 'PhotographerOwner' && mode === 'register' ? '/panel' : '/kasam');
    } catch (err: any) {
      setError(err.message || 'İşlem başarısız.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex min-h-[calc(100vh-4rem)] items-center justify-center px-4 py-12">
      <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
        <div className="flex flex-col items-center text-center mb-6">
          <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-indigo-600 text-white mb-3">
            <Camera className="h-6 w-6" />
          </div>
          <h1 className="text-2xl font-bold text-slate-900">
            {mode === 'login' ? 'FotoAL’a Giriş Yap' : 'FotoAL Hesabı Oluştur'}
          </h1>
          <p className="mt-1 text-sm text-slate-500">
            {mode === 'login' ? 'Fotoğraf Kasam ve randevularınıza erişin.' : 'Fotoğraflarınızı güvenle saklayın veya stüdyonuzu yönetin.'}
          </p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-4">
          {mode === 'register' && (
            <>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Ad</label>
                  <input required value={firstName} onChange={e => setFirstName(e.target.value)} className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm" />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Soyad</label>
                  <input required value={lastName} onChange={e => setLastName(e.target.value)} className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm" />
                </div>
              </div>
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Hesap Türü</label>
                <select value={role} onChange={e => setRole(e.target.value)} className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm bg-white">
                  <option value="Customer">Müşteri (Fotoğraf Kasam)</option>
                  <option value="PhotographerOwner">Fotoğrafçı / Stüdyo Sahibi</option>
                </select>
              </div>
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Telefon Numarası</label>
                <input value={phoneNumber} onChange={e => setPhoneNumber(e.target.value)} placeholder="05XX XXX XX XX" className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm" />
              </div>
            </>
          )}

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">E-posta</label>
            <input type="email" required value={email} onChange={e => setEmail(e.target.value)} className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm" />
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Şifre</label>
            <input type="password" required value={password} onChange={e => setPassword(e.target.value)} className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm" />
          </div>

          {error && <div className="rounded-xl bg-red-50 p-3 text-xs font-medium text-red-700">{error}</div>}

          <button
            type="submit"
            disabled={loading}
            className="w-full rounded-xl bg-indigo-600 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 disabled:opacity-50"
          >
            {loading ? 'İşleniyor...' : mode === 'login' ? 'Giriş Yap' : 'Kayıt Ol'}
          </button>
        </form>

        <div className="mt-4">
          <button
            type="button"
            onClick={() => setGmailOpen(!gmailOpen)}
            className="w-full flex items-center justify-center gap-2 rounded-xl border border-slate-300 bg-white py-2.5 text-sm font-semibold text-slate-700 hover:bg-slate-50 transition-colors"
          >
            <span className="font-bold text-red-500">G</span> Gmail ile Hızlı Giriş
          </button>

          {gmailOpen && (
            <form
              onSubmit={async (e) => {
                e.preventDefault();
                setError('');
                setLoading(true);
                try {
                  const parts = gmailName.trim().split(' ');
                  await loginWithGoogle(gmailEmail, parts[0] || 'Google', parts.slice(1).join(' ') || 'Kullanıcısı');
                  navigate('/kasam');
                } catch (err: any) {
                  setError(err.message || 'Gmail girişi başarısız.');
                } finally {
                  setLoading(false);
                }
              }}
              className="mt-3 space-y-2 rounded-xl border border-slate-200 bg-slate-50 p-3"
            >
              <input
                type="email"
                required
                value={gmailEmail}
                onChange={e => setGmailEmail(e.target.value)}
                placeholder="ornek@gmail.com"
                className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs"
              />
              <input
                type="text"
                value={gmailName}
                onChange={e => setGmailName(e.target.value)}
                placeholder="Ad Soyad (Opsiyonel)"
                className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs"
              />
              <button type="submit" disabled={loading} className="w-full rounded-lg bg-slate-900 py-2 text-xs font-semibold text-white">
                Gmail ile Devam Et
              </button>
            </form>
          )}
        </div>

        {mode === 'login' && (
          <div className="mt-6 rounded-xl bg-slate-50 p-3 text-xs text-slate-600 space-y-1">
            <div className="font-semibold text-slate-700">Demo Hesaplar:</div>
            <div>Müşteri: <code>zeynep@example.com</code> / <code>Musteri123!</code></div>
            <div>Fotoğrafçı: <code>ahmet@yilmazfotograf.com</code> / <code>Foto123!</code></div>
            <div>Admin: <code>admin@fotoal.com</code> / <code>Admin123!</code></div>
          </div>
        )}

        <div className="mt-6 text-center text-sm text-slate-600">
          {mode === 'login' ? (
            <>Hesabınız yok mu? <Link to="/kayit" className="font-semibold text-indigo-600 hover:underline">Kayıt Olun</Link></>
          ) : (
            <>Zaten hesabınız var mı? <Link to="/giris" className="font-semibold text-indigo-600 hover:underline">Giriş Yapın</Link></>
          )}
        </div>
      </div>
    </div>
  );
};
