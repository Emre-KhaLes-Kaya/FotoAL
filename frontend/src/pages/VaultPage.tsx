import React, { useEffect, useState } from 'react';
import { FolderHeart, Download, Calendar, ShieldAlert, CheckCircle2, ShoppingBag } from 'lucide-react';
import { apiFetch, API_ORIGIN } from '../services/api';
import { useAuth } from '../context/AuthContext';

interface DeliveryPhoto {
  id: string;
  fileAssetId: string;
  fileName: string;
  sizeBytes: number;
  signedUrl: string;
}

interface VaultDelivery {
  id: string;
  title: string;
  shootType: string;
  note?: string;
  status: string;
  storeName: string;
  storeSlug: string;
  createdAt: string;
  expiresAtUtc: string;
  allowOriginalDownload: boolean;
  photos: DeliveryPhoto[];
}

export const VaultPage: React.FC = () => {
  const { user, refreshMe } = useAuth();
  const [tab, setTab] = useState<'vault' | 'appointments' | 'orders'>('vault');
  const [deliveries, setDeliveries] = useState<VaultDelivery[]>([]);
  const [appointments, setAppointments] = useState<any[]>([]);
  const [orders, setOrders] = useState<any[]>([]);
  const [shootFilter, setShootFilter] = useState('');
  const [otpCode, setOtpCode] = useState('');
  const [devCode, setDevCode] = useState('');
  const [otpMsg, setOtpMsg] = useState('');

  const loadData = () => {
    const params = shootFilter ? `?shootType=${encodeURIComponent(shootFilter)}` : '';
    apiFetch<VaultDelivery[]>(`/deliveries/vault${params}`).then(setDeliveries).catch(() => {});
    apiFetch<any[]>('/appointments/my').then(setAppointments).catch(() => {});
    apiFetch<any[]>('/orders/my').then(setOrders).catch(() => {});
  };

  useEffect(() => {
    if (user) loadData();
  }, [user, shootFilter]);

  const requestPhoneOtp = async () => {
    if (!user?.phoneNumber) return;
    const res = await apiFetch<{ devCode?: string }>('/auth/otp/request', {
      method: 'POST',
      body: JSON.stringify({ contactType: 2, targetValue: user.phoneNumber })
    });
    if (res.devCode) setDevCode(res.devCode);
  };

  const verifyPhoneOtp = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!user?.phoneNumber) return;
    const res = await apiFetch<{ message: string; claimedDeliveriesCount: number }>('/auth/otp/verify', {
      method: 'POST',
      body: JSON.stringify({ contactType: 2, targetValue: user.phoneNumber, code: otpCode })
    });
    setOtpMsg(`${res.message} (${res.claimedDeliveriesCount} bekleyen teslimat hesabınıza bağlandı.)`);
    await refreshMe();
    loadData();
  };

  if (!user) return <div className="p-12 text-center text-slate-600">Lütfen giriş yapınız.</div>;

  return (
    <div className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-8">
        <div>
          <h1 className="text-3xl font-bold text-slate-900 flex items-center gap-2.5">
            <FolderHeart className="h-8 w-8 text-indigo-600" /> Fotoğraf Kasam
          </h1>
          <p className="mt-1 text-slate-600">Tüm fotoğrafçılardan gelen dijital teslimatlarınız tek güvenli arşivde.</p>
        </div>
      </div>

      {/* Phone verification banner for claiming walk-in deliveries */}
      {!user.phoneVerified && user.phoneNumber && (
        <div className="mb-8 rounded-2xl border border-amber-200 bg-amber-50 p-5">
          <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
            <div className="flex items-start gap-3">
              <ShieldAlert className="h-5 w-5 text-amber-600 mt-0.5" />
              <div>
                <h3 className="text-sm font-bold text-amber-900">Telefon Numaranızı Doğrulayın ({user.phoneNumber})</h3>
                <p className="text-xs text-amber-800 mt-0.5">
                  Dükkânda randevusuz çektirdiğiniz fotoğrafların hesabınıza otomatik bağlanması için telefon doğrulaması gereklidir.
                </p>
                {devCode && <p className="text-xs font-mono font-bold text-indigo-700 mt-1">Geliştirici Mock OTP Kodu: {devCode}</p>}
              </div>
            </div>
            <div className="flex items-center gap-2">
              <button onClick={requestPhoneOtp} className="rounded-xl bg-amber-600 px-3.5 py-2 text-xs font-semibold text-white hover:bg-amber-700">
                Kod Gönder
              </button>
              <form onSubmit={verifyPhoneOtp} className="flex items-center gap-2">
                <input
                  value={otpCode}
                  onChange={e => setOtpCode(e.target.value)}
                  placeholder="6 haneli kod"
                  className="w-28 rounded-xl border border-amber-300 bg-white px-3 py-2 text-xs"
                />
                <button type="submit" className="rounded-xl bg-slate-900 px-3.5 py-2 text-xs font-semibold text-white">Doğrula</button>
              </form>
            </div>
          </div>
        </div>
      )}

      {otpMsg && (
        <div className="mb-6 flex items-center gap-2 rounded-xl bg-emerald-50 border border-emerald-200 p-4 text-sm text-emerald-800">
          <CheckCircle2 className="h-5 w-5 text-emerald-600" /> {otpMsg}
        </div>
      )}

      {/* Tabs */}
      <div className="flex gap-2 border-b border-slate-200 mb-6">
        <button
          onClick={() => setTab('vault')}
          className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors ${tab === 'vault' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-600'}`}
        >
          Teslimatlarım ({deliveries.length})
        </button>
        <button
          onClick={() => setTab('appointments')}
          className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors ${tab === 'appointments' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-600'}`}
        >
          Randevularım ({appointments.length})
        </button>
        <button
          onClick={() => setTab('orders')}
          className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors ${tab === 'orders' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-600'}`}
        >
          Baskı Siparişlerim ({orders.length})
        </button>
      </div>

      {tab === 'vault' && (
        <div>
          <div className="mb-6 flex items-center gap-3">
            <select
              value={shootFilter}
              onChange={e => setShootFilter(e.target.value)}
              className="rounded-xl border border-slate-200 bg-white px-3.5 py-2 text-sm"
            >
              <option value="">Tüm Çekim Türleri</option>
              {['Vesikalık', 'Biyometrik', 'Portre', 'Aile', 'Düğün / Nişan', 'Diğer'].map(t => (
                <option key={t} value={t}>{t}</option>
              ))}
            </select>
          </div>

          {deliveries.length === 0 ? (
            <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center text-slate-500">
              Henüz Fotoğraf Kasam'da teslimatınız bulunmuyor.
            </div>
          ) : (
            <div className="space-y-6">
              {deliveries.map(d => (
                <div key={d.id} className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
                  <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2 pb-4 border-b border-slate-100">
                    <div>
                      <div className="flex items-center gap-2">
                        <span className="rounded-full bg-indigo-50 px-2.5 py-0.5 text-xs font-semibold text-indigo-700">{d.shootType}</span>
                        <span className="text-xs text-slate-500">{d.storeName}</span>
                      </div>
                      <h3 className="mt-1 text-lg font-bold text-slate-900">{d.title}</h3>
                    </div>
                    <div className="text-xs text-slate-500">
                      Saklama Sonu: {new Date(d.expiresAtUtc).toLocaleDateString('tr-TR')}
                    </div>
                  </div>

                  <div className="mt-4 grid grid-cols-2 sm:grid-cols-4 md:grid-cols-6 gap-4">
                    {d.photos.map(p => (
                      <div key={p.id} className="group relative rounded-xl border border-slate-200 overflow-hidden bg-slate-100">
                        <img
                          src={`${API_ORIGIN}${p.signedUrl}`}
                          alt={p.fileName}
                          className="h-36 w-full object-cover"
                        />
                        <div className="p-2 bg-white flex items-center justify-between gap-1">
                          <span className="truncate text-xs text-slate-600">{p.fileName}</span>
                          <a
                            href={`${API_ORIGIN}${p.signedUrl}`}
                            download={p.fileName}
                            target="_blank"
                            rel="noreferrer"
                            className="rounded-lg p-1.5 text-indigo-600 hover:bg-indigo-50"
                            title="İndir"
                          >
                            <Download className="h-4 w-4" />
                          </a>
                        </div>
                      </div>
                    ))}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {tab === 'appointments' && (
        <div className="space-y-3">
          {appointments.map(a => (
            <div key={a.id} className="flex items-center justify-between rounded-2xl border border-slate-200 bg-white p-5">
              <div className="flex items-center gap-3">
                <Calendar className="h-5 w-5 text-indigo-600" />
                <div>
                  <div className="font-bold text-slate-900">{a.storeName} — {a.serviceName}</div>
                  <div className="text-xs text-slate-500">{new Date(a.startAtUtc).toLocaleString('tr-TR')}</div>
                </div>
              </div>
              <span className="rounded-full bg-slate-100 px-3 py-1 text-xs font-semibold text-slate-700">{a.status}</span>
            </div>
          ))}
        </div>
      )}

      {tab === 'orders' && (
        <div className="space-y-3">
          {orders.map(o => (
            <div key={o.id} className="flex items-center justify-between rounded-2xl border border-slate-200 bg-white p-5">
              <div className="flex items-center gap-3">
                <ShoppingBag className="h-5 w-5 text-indigo-600" />
                <div>
                  <div className="font-bold text-slate-900">{o.orderNumber} — {o.storeName}</div>
                  <div className="text-xs text-slate-500">{o.totalAmount.toLocaleString('tr-TR')} ₺</div>
                </div>
              </div>
              <span className="rounded-full bg-slate-100 px-3 py-1 text-xs font-semibold text-slate-700">{o.status}</span>
            </div>
          ))}
        </div>
      )}
    </div>
  );
};
