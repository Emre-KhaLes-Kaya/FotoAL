import React, { useEffect, useState } from 'react';
import { UploadCloud, Calendar, Package, PlusCircle, CheckCircle2, Search } from 'lucide-react';
import { apiFetch } from '../services/api';

export const PhotographerDashboard: React.FC = () => {
  const [stores, setStores] = useState<any[]>([]);
  const [selectedStoreId, setSelectedStoreId] = useState('');
  const [tab, setTab] = useState<'new-delivery' | 'deliveries' | 'appointments' | 'orders'>('new-delivery');
  const [appointments, setAppointments] = useState<any[]>([]);
  const [deliveries, setDeliveries] = useState<any[]>([]);
  const [orders, setOrders] = useState<any[]>([]);

  // New delivery form
  const [phone, setPhone] = useState('');
  const [email, setEmail] = useState('');
  const [lookupResult, setLookupResult] = useState<{ found: boolean; displayName?: string } | null>(null);
  const [title, setTitle] = useState('');
  const [shootType, setShootType] = useState('Biyometrik');
  const [files, setFiles] = useState<FileList | null>(null);
  const [msg, setMsg] = useState('');
  const [err, setErr] = useState('');

  useEffect(() => {
    apiFetch<any[]>('/stores/my').then(s => {
      setStores(s);
      if (s.length > 0) setSelectedStoreId(s[0].id);
    }).catch(() => {});
  }, []);

  const loadStoreData = () => {
    if (!selectedStoreId) return;
    apiFetch<any[]>(`/appointments/store/${selectedStoreId}`).then(setAppointments).catch(() => {});
    apiFetch<any[]>(`/deliveries/store/${selectedStoreId}`).then(setDeliveries).catch(() => {});
    apiFetch<any[]>(`/orders/store/${selectedStoreId}`).then(setOrders).catch(() => {});
  };

  useEffect(() => {
    loadStoreData();
  }, [selectedStoreId]);

  const handleLookup = async () => {
    const params = new URLSearchParams();
    if (phone) params.set('phone', phone);
    if (email) params.set('email', email);
    const res = await apiFetch<{ found: boolean; displayName?: string }>(`/deliveries/lookup-customer?${params.toString()}`);
    setLookupResult(res);
  };

  const handleCreateDelivery = async (e: React.FormEvent) => {
    e.preventDefault();
    setMsg(''); setErr('');
    try {
      const created = await apiFetch<{ id: string }>('/deliveries', {
        method: 'POST',
        body: JSON.stringify({
          storeId: selectedStoreId,
          title,
          shootType,
          customerPhone: phone || null,
          customerEmail: email || null
        })
      });

      if (files && files.length > 0) {
        const fd = new FormData();
        Array.from(files).forEach(f => fd.append('files', f));
        await apiFetch(`/deliveries/${created.id}/photos`, { method: 'POST', body: fd });
      }

      setMsg('Fotoğraf teslimatı başarıyla oluşturuldu!');
      setTitle(''); setPhone(''); setEmail(''); setFiles(null); setLookupResult(null);
      loadStoreData();
    } catch (e: any) {
      setErr(e.message || 'Teslimat oluşturulamadı.');
    }
  };

  const updateApptStatus = async (id: string, status: number) => {
    await apiFetch(`/appointments/${id}/status`, {
      method: 'PATCH',
      body: JSON.stringify({ status })
    });
    loadStoreData();
  };

  return (
    <div className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-8">
        <div>
          <h1 className="text-3xl font-bold text-slate-900">Fotoğrafçı Yönetim Paneli</h1>
          <p className="mt-1 text-slate-600">Randevularınızı, dijital teslimatlarınızı ve siparişlerinizi yönetin.</p>
        </div>
        {stores.length > 0 && (
          <select
            value={selectedStoreId}
            onChange={e => setSelectedStoreId(e.target.value)}
            className="rounded-xl border border-slate-200 bg-white px-4 py-2 text-sm font-semibold"
          >
            {stores.map(s => <option key={s.id} value={s.id}>{s.name}</option>)}
          </select>
        )}
      </div>

      {/* Navigation */}
      <div className="flex flex-wrap gap-2 border-b border-slate-200 mb-6">
        <button onClick={() => setTab('new-delivery')} className={`inline-flex items-center gap-1.5 px-4 py-2.5 text-sm font-semibold border-b-2 ${tab === 'new-delivery' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-600'}`}>
          <PlusCircle className="h-4 w-4" /> Yeni Fotoğraf Teslimatı
        </button>
        <button onClick={() => setTab('deliveries')} className={`inline-flex items-center gap-1.5 px-4 py-2.5 text-sm font-semibold border-b-2 ${tab === 'deliveries' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-600'}`}>
          <UploadCloud className="h-4 w-4" /> Teslimatlar ({deliveries.length})
        </button>
        <button onClick={() => setTab('appointments')} className={`inline-flex items-center gap-1.5 px-4 py-2.5 text-sm font-semibold border-b-2 ${tab === 'appointments' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-600'}`}>
          <Calendar className="h-4 w-4" /> Randevular ({appointments.length})
        </button>
        <button onClick={() => setTab('orders')} className={`inline-flex items-center gap-1.5 px-4 py-2.5 text-sm font-semibold border-b-2 ${tab === 'orders' ? 'border-indigo-600 text-indigo-600' : 'border-transparent text-slate-600'}`}>
          <Package className="h-4 w-4" /> Siparişler ({orders.length})
        </button>
      </div>

      {tab === 'new-delivery' && (
        <div className="max-w-2xl rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
          <h2 className="text-lg font-bold text-slate-900 mb-4">Hızlı Fotoğraf Teslimatı (Randevusuz / Dükkân İçi)</h2>
          <form onSubmit={handleCreateDelivery} className="space-y-4">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Müşteri Telefonu</label>
                <input value={phone} onChange={e => setPhone(e.target.value)} placeholder="05XX XXX XX XX" className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm" />
              </div>
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Müşteri E-postası</label>
                <input type="email" value={email} onChange={e => setEmail(e.target.value)} placeholder="ornek@mail.com" className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm" />
              </div>
            </div>

            <div className="flex items-center gap-3">
              <button type="button" onClick={handleLookup} className="inline-flex items-center gap-1.5 rounded-xl bg-slate-100 px-3.5 py-2 text-xs font-semibold text-slate-800 hover:bg-slate-200">
                <Search className="h-3.5 w-3.5" /> Müşteri Ara
              </button>
              {lookupResult && (
                <span className="text-xs font-medium text-slate-600">
                  {lookupResult.found ? `Kayıtlı Müşteri Bulundu: ${lookupResult.displayName}` : 'Kayıtlı hesap bulunamadı — Bekleyen teslimat olarak oluşturulacak.'}
                </span>
              )}
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Teslimat Başlığı</label>
                <input required value={title} onChange={e => setTitle(e.target.value)} placeholder="Örn: Biyometrik Çekim" className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm" />
              </div>
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Çekim Türü</label>
                <select value={shootType} onChange={e => setShootType(e.target.value)} className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm bg-white">
                  {['Biyometrik', 'Vesikalık', 'Portre', 'Aile', 'Düğün / Nişan', 'Diğer'].map(t => <option key={t} value={t}>{t}</option>)}
                </select>
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">Fotoğrafları Seçin (JPG, PNG, WEBP)</label>
              <input type="file" multiple accept="image/jpeg,image/png,image/webp" onChange={e => setFiles(e.target.files)} className="w-full text-sm text-slate-600" />
            </div>

            {msg && <div className="flex items-center gap-2 rounded-xl bg-emerald-50 p-3 text-xs font-medium text-emerald-800"><CheckCircle2 className="h-4 w-4" /> {msg}</div>}
            {err && <div className="rounded-xl bg-red-50 p-3 text-xs font-medium text-red-700">{err}</div>}

            <button type="submit" className="rounded-xl bg-indigo-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700">
              Teslimatı Oluştur ve Gönder
            </button>
          </form>
        </div>
      )}

      {tab === 'deliveries' && (
        <div className="space-y-3">
          {deliveries.map(d => (
            <div key={d.id} className="flex items-center justify-between rounded-2xl border border-slate-200 bg-white p-5">
              <div>
                <div className="font-bold text-slate-900">{d.title} ({d.shootType})</div>
                <div className="text-xs text-slate-500">{d.photoCount} fotoğraf • {d.pendingTarget ? `Bekleyen: ${d.pendingTarget}` : 'Hesaba bağlı'}</div>
              </div>
              <span className="rounded-full bg-indigo-50 px-3 py-1 text-xs font-semibold text-indigo-700">{d.status}</span>
            </div>
          ))}
        </div>
      )}

      {tab === 'appointments' && (
        <div className="space-y-3">
          {appointments.map(a => (
            <div key={a.id} className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 rounded-2xl border border-slate-200 bg-white p-5">
              <div>
                <div className="font-bold text-slate-900">{a.customerName} — {a.serviceName}</div>
                <div className="text-xs text-slate-500">{new Date(a.startAtUtc).toLocaleString('tr-TR')} • {a.quotedPrice} ₺</div>
              </div>
              <div className="flex items-center gap-2">
                <span className="rounded-full bg-slate-100 px-3 py-1 text-xs font-semibold text-slate-700">{a.status}</span>
                {a.status === 'Pending' && (
                  <>
                    <button onClick={() => updateApptStatus(a.id, 2)} className="rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-semibold text-white">Onayla</button>
                    <button onClick={() => updateApptStatus(a.id, 5)} className="rounded-lg bg-red-600 px-3 py-1.5 text-xs font-semibold text-white">Reddet</button>
                  </>
                )}
                {a.status === 'Confirmed' && (
                  <button onClick={() => updateApptStatus(a.id, 3)} className="rounded-lg bg-indigo-600 px-3 py-1.5 text-xs font-semibold text-white">Tamamlandı</button>
                )}
              </div>
            </div>
          ))}
        </div>
      )}

      {tab === 'orders' && (
        <div className="space-y-3">
          {orders.map(o => (
            <div key={o.id} className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 rounded-2xl border border-slate-200 bg-white p-5">
              <div>
                <div className="font-bold text-slate-900">{o.orderNumber} — {o.customerName}</div>
                <div className="text-xs text-slate-500">{o.totalAmount} ₺ • Ödeme: {o.paymentStatus}</div>
              </div>
              <div className="flex items-center gap-2">
                <span className="rounded-full bg-slate-100 px-3 py-1 text-xs font-semibold text-slate-700">{o.status}</span>
                {o.status === 'Pending' && (
                  <button
                    onClick={async () => { await apiFetch(`/orders/${o.id}/status`, { method: 'PATCH', body: JSON.stringify(2) }); loadStoreData(); }}
                    className="rounded-lg bg-indigo-600 px-3 py-1.5 text-xs font-semibold text-white"
                  >
                    Hazırla
                  </button>
                )}
                {o.status === 'Preparing' && (
                  <button
                    onClick={async () => { await apiFetch(`/orders/${o.id}/status`, { method: 'PATCH', body: JSON.stringify(3) }); loadStoreData(); }}
                    className="rounded-lg bg-amber-600 px-3 py-1.5 text-xs font-semibold text-white"
                  >
                    Teslime Hazır
                  </button>
                )}
                {o.status === 'ReadyForPickup' && (
                  <button
                    onClick={async () => { await apiFetch(`/orders/${o.id}/status`, { method: 'PATCH', body: JSON.stringify(4) }); loadStoreData(); }}
                    className="rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-semibold text-white"
                  >
                    Teslim Edildi
                  </button>
                )}
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
};
