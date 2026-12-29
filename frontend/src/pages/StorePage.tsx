import React, { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { MapPin, Phone, Clock, Calendar, Printer, CheckCircle2 } from 'lucide-react';
import { apiFetch } from '../services/api';
import { useAuth } from '../context/AuthContext';

interface ServiceItem {
  id: string;
  name: string;
  category: string;
  description?: string;
  price: number;
  durationMinutes: number;
}

interface ProductVariant {
  id: string;
  size: string;
  finish: string;
  hasBorder: boolean;
  unitPrice: number;
}

interface StoreDetail {
  id: string;
  name: string;
  slug: string;
  description?: string;
  city: string;
  district: string;
  address?: string;
  phone?: string;
  services: ServiceItem[];
  products: { id: string; name: string; description?: string; variants: ProductVariant[] }[];
}

export const StorePage: React.FC = () => {
  const { slug } = useParams<{ slug: string }>();
  const { user } = useAuth();
  const navigate = useNavigate();

  const [store, setStore] = useState<StoreDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [selectedService, setSelectedService] = useState<ServiceItem | null>(null);
  const [date, setDate] = useState(() => new Date(Date.now() + 86400000).toISOString().split('T')[0]);
  const [slots, setSlots] = useState<{ startAtUtc: string; localTime: string }[]>([]);
  const [selectedSlot, setSelectedSlot] = useState<string>('');
  const [note, setNote] = useState('');
  const [bookingMsg, setBookingMsg] = useState('');
  const [errorMsg, setErrorMsg] = useState('');

  useEffect(() => {
    setLoading(true);
    apiFetch<StoreDetail>(`/stores/${slug}`)
      .then(setStore)
      .catch(() => setStore(null))
      .finally(() => setLoading(false));
  }, [slug]);

  useEffect(() => {
    if (!store || !selectedService || !date) return;
    apiFetch<{ startAtUtc: string; localTime: string }[]>(
      `/appointments/slots?storeId=${store.id}&serviceId=${selectedService.id}&date=${date}`
    )
      .then(s => { setSlots(s); setSelectedSlot(s[0]?.startAtUtc || ''); })
      .catch(() => setSlots([]));
  }, [store, selectedService, date]);

  const handleBook = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!user) { navigate('/giris'); return; }
    if (!store || !selectedService || !selectedSlot) return;
    setErrorMsg('');
    setBookingMsg('');
    try {
      await apiFetch('/appointments', {
        method: 'POST',
        body: JSON.stringify({
          storeId: store.id,
          serviceId: selectedService.id,
          startAtUtc: selectedSlot,
          customerNote: note
        })
      });
      setBookingMsg('Randevunuz başarıyla oluşturuldu! Fotoğraf Kasam > Randevularım sekmesinden takip edebilirsiniz.');
      setSelectedService(null);
    } catch (err: any) {
      setErrorMsg(err.message || 'Randevu oluşturulamadı.');
    }
  };

  if (loading) return <div className="mx-auto max-w-5xl p-8"><div className="h-64 animate-pulse rounded-2xl bg-slate-200" /></div>;
  if (!store) return <div className="mx-auto max-w-5xl p-12 text-center text-slate-600">Mağaza bulunamadı.</div>;

  return (
    <div className="mx-auto max-w-6xl px-4 py-10 sm:px-6 lg:px-8">
      {/* Header */}
      <div className="rounded-2xl border border-slate-200 bg-white p-6 sm:p-8 shadow-sm">
        <div className="flex flex-col md:flex-row md:items-center md:justify-between gap-4">
          <div>
            <h1 className="text-3xl font-bold text-slate-900">{store.name}</h1>
            <div className="mt-2 flex flex-wrap items-center gap-4 text-sm text-slate-600">
              <span className="inline-flex items-center gap-1.5"><MapPin className="h-4 w-4 text-indigo-500" /> {store.address || `${store.district}, ${store.city}`}</span>
              {store.phone && <span className="inline-flex items-center gap-1.5"><Phone className="h-4 w-4 text-indigo-500" /> {store.phone}</span>}
            </div>
            <p className="mt-3 text-slate-600 max-w-2xl">{store.description}</p>
          </div>
        </div>
      </div>

      {bookingMsg && (
        <div className="mt-6 flex items-center gap-2 rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm font-medium text-emerald-800">
          <CheckCircle2 className="h-5 w-5 text-emerald-600" />
          {bookingMsg}
        </div>
      )}

      {/* Services */}
      <div className="mt-8 grid grid-cols-1 gap-8 lg:grid-cols-3">
        <div className="lg:col-span-2 space-y-4">
          <h2 className="text-xl font-bold text-slate-900">Hizmetler ve Fiyatlar</h2>
          {store.services.map(sv => (
            <div key={sv.id} className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
              <div>
                <div className="flex items-center gap-2">
                  <span className="rounded-full bg-indigo-50 px-2.5 py-0.5 text-xs font-semibold text-indigo-700">{sv.category}</span>
                  <span className="inline-flex items-center gap-1 text-xs text-slate-500"><Clock className="h-3.5 w-3.5" /> {sv.durationMinutes} dk</span>
                </div>
                <h3 className="mt-1.5 text-base font-bold text-slate-900">{sv.name}</h3>
                {sv.description && <p className="mt-1 text-sm text-slate-600">{sv.description}</p>}
              </div>
              <div className="flex sm:flex-col items-center sm:items-end justify-between gap-2">
                <div className="text-lg font-bold text-slate-900">{sv.price.toLocaleString('tr-TR')} ₺</div>
                <button
                  onClick={() => setSelectedService(sv)}
                  className="inline-flex items-center gap-1.5 rounded-xl bg-indigo-600 px-4 py-2 text-sm font-semibold text-white hover:bg-indigo-700 transition-colors"
                >
                  <Calendar className="h-4 w-4" /> Randevu Al
                </button>
              </div>
            </div>
          ))}

          {/* Print Products */}
          {store.products.length > 0 && (
            <div className="pt-6 space-y-4">
              <h2 className="text-xl font-bold text-slate-900 flex items-center gap-2">
                <Printer className="h-5 w-5 text-indigo-600" /> Fotoğraf Baskı Ürünleri
              </h2>
              {store.products.map(p => (
                <div key={p.id} className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
                  <h3 className="font-bold text-slate-900">{p.name}</h3>
                  <p className="text-sm text-slate-600 mt-1">{p.description}</p>
                  <div className="mt-3 grid grid-cols-1 sm:grid-cols-3 gap-2">
                    {p.variants.map(v => (
                      <div key={v.id} className="rounded-xl border border-slate-200 bg-slate-50 p-3 text-sm flex flex-col justify-between">
                        <div>
                          <div className="font-semibold text-slate-900">{v.size} • {v.finish}</div>
                          <div className="text-xs text-slate-500">{v.hasBorder ? 'Kenarlı' : 'Kenarsız'}</div>
                          <div className="mt-1 font-bold text-indigo-600">{v.unitPrice.toLocaleString('tr-TR')} ₺</div>
                        </div>
                        <button
                          type="button"
                          onClick={async () => {
                            if (!user) { navigate('/giris'); return; }
                            try {
                              const ord = await apiFetch<{ id: string; orderNumber: string; totalAmount: number }>('/orders', {
                                method: 'POST',
                                body: JSON.stringify({ storeId: store.id, items: [{ productVariantId: v.id, quantity: 1 }], note: 'Mağaza sayfasından baskı siparişi' })
                              });
                              await apiFetch(`/orders/${ord.id}/mock-pay`, {
                                method: 'POST',
                                body: JSON.stringify({ idempotencyKey: `web-${ord.id}` })
                              });
                              setBookingMsg(`Baskı siparişiniz (${ord.orderNumber} - ${ord.totalAmount} ₺) oluşturuldu ve Sandbox ile ödendi!`);
                            } catch (err: any) {
                              setErrorMsg(err.message || 'Sipariş oluşturulamadı.');
                            }
                          }}
                          className="mt-3 w-full rounded-lg bg-slate-900 py-1.5 text-xs font-semibold text-white hover:bg-slate-800 transition-colors"
                        >
                          1 Adet Sipariş Ver
                        </button>
                      </div>
                    ))}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>

        {/* Booking Panel */}
        <div>
          <div className="sticky top-24 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
            <h3 className="text-lg font-bold text-slate-900">Randevu Oluştur</h3>
            {!selectedService ? (
              <p className="mt-2 text-sm text-slate-500">Soldaki listeden bir hizmet seçerek uygun saatleri görebilirsiniz.</p>
            ) : (
              <form onSubmit={handleBook} className="mt-4 space-y-4">
                <div className="rounded-xl bg-indigo-50 p-3 text-sm">
                  <div className="font-semibold text-indigo-900">{selectedService.name}</div>
                  <div className="text-indigo-700">{selectedService.price.toLocaleString('tr-TR')} ₺ • {selectedService.durationMinutes} dk</div>
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Tarih</label>
                  <input
                    type="date"
                    value={date}
                    min={new Date().toISOString().split('T')[0]}
                    onChange={e => setDate(e.target.value)}
                    className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm"
                  />
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Uygun Saatler (Europe/Istanbul)</label>
                  {slots.length === 0 ? (
                    <p className="text-xs text-amber-600">Bu tarihte uygun saat bulunamadı.</p>
                  ) : (
                    <div className="grid grid-cols-3 gap-2 max-h-40 overflow-y-auto">
                      {slots.map(s => (
                        <button
                          type="button"
                          key={s.startAtUtc}
                          onClick={() => setSelectedSlot(s.startAtUtc)}
                          className={`rounded-lg border py-1.5 text-xs font-semibold transition-colors ${
                            selectedSlot === s.startAtUtc
                              ? 'border-indigo-600 bg-indigo-600 text-white'
                              : 'border-slate-200 bg-white text-slate-700 hover:border-indigo-300'
                          }`}
                        >
                          {s.localTime}
                        </button>
                      ))}
                    </div>
                  )}
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Notunuz (Opsiyonel)</label>
                  <textarea
                    rows={2}
                    value={note}
                    onChange={e => setNote(e.target.value)}
                    placeholder="Örn: Bebek vesikalık çekimi..."
                    className="w-full rounded-xl border border-slate-200 px-3 py-2 text-sm"
                  />
                </div>

                {errorMsg && <p className="text-xs text-red-600">{errorMsg}</p>}

                <button
                  type="submit"
                  disabled={!selectedSlot}
                  className="w-full rounded-xl bg-indigo-600 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 disabled:opacity-50"
                >
                  {user ? 'Randevuyu Onayla' : 'Giriş Yap ve Randevu Al'}
                </button>
              </form>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
