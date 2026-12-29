import React, { useEffect, useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { Search, MapPin, ShieldCheck, CalendarCheck, FolderHeart, Camera, ArrowRight } from 'lucide-react';
import { apiFetch } from '../services/api';

interface District { id: number; name: string; }
interface City { id: number; name: string; districts: District[]; }

export const HomePage: React.FC = () => {
  const navigate = useNavigate();
  const [cities, setCities] = useState<City[]>([]);
  const [cityId, setCityId] = useState<string>('');
  const [districtId, setDistrictId] = useState<string>('');
  const [q, setQ] = useState('');

  useEffect(() => {
    apiFetch<City[]>('/stores/cities').then(setCities).catch(() => {});
  }, []);

  const selectedCity = cities.find(c => String(c.id) === cityId);

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
    const params = new URLSearchParams();
    if (cityId) params.set('cityId', cityId);
    if (districtId) params.set('districtId', districtId);
    if (q) params.set('q', q);
    navigate(`/kesfet?${params.toString()}`);
  };

  return (
    <div className="min-h-screen flex flex-col">
      {/* Hero */}
      <section className="relative bg-white border-b border-slate-200">
        <div className="mx-auto max-w-7xl px-4 py-16 sm:px-6 lg:px-8 lg:py-24">
          <div className="mx-auto max-w-3xl text-center">
            <span className="inline-flex items-center gap-1.5 rounded-full bg-indigo-50 px-3 py-1 text-xs font-semibold text-indigo-700 mb-6">
              Türkiye'nin Dijital Fotoğrafçı Platformu
            </span>
            <h1 className="text-4xl font-extrabold tracking-tight text-slate-900 sm:text-5xl">
              Fotoğrafçını Bul, Randevunu Al, Fotoğrafların <span className="text-indigo-600">Kasanda</span> Kalsın.
            </h1>
            <p className="mt-5 text-lg text-slate-600">
              WhatsApp linklerinde kaybolan fotoğraflara son. Biyometrik, vesikalık, portre ve düğün çekimlerinizi tek güvenli FotoAL hesabınızda toplayın.
            </p>

            {/* Search Bar */}
            <form onSubmit={handleSearch} className="mt-10 rounded-2xl border border-slate-200 bg-white p-3 shadow-lg shadow-slate-200/50">
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-4">
                <select
                  value={cityId}
                  onChange={e => { setCityId(e.target.value); setDistrictId(''); }}
                  className="rounded-xl border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-sm text-slate-800 focus:border-indigo-500 focus:outline-none"
                >
                  <option value="">Tüm İller</option>
                  {cities.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>

                <select
                  value={districtId}
                  onChange={e => setDistrictId(e.target.value)}
                  disabled={!selectedCity}
                  className="rounded-xl border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-sm text-slate-800 focus:border-indigo-500 focus:outline-none disabled:opacity-50"
                >
                  <option value="">Tüm İlçeler</option>
                  {selectedCity?.districts.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}
                </select>

                <input
                  type="text"
                  value={q}
                  onChange={e => setQ(e.target.value)}
                  placeholder="Stüdyo veya hizmet ara..."
                  className="rounded-xl border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-sm text-slate-800 focus:border-indigo-500 focus:outline-none"
                />

                <button
                  type="submit"
                  className="inline-flex items-center justify-center gap-2 rounded-xl bg-indigo-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 transition-colors"
                >
                  <Search className="h-4 w-4" />
                  Fotoğrafçı Bul
                </button>
              </div>
            </form>

            {/* Popular categories */}
            <div className="mt-6 flex flex-wrap items-center justify-center gap-2 text-xs">
              <span className="text-slate-500 mr-1">Popüler:</span>
              {['Biyometrik', 'Vesikalık', 'Portre', 'Aile', 'Düğün / Nişan'].map(cat => (
                <Link
                  key={cat}
                  to={`/kesfet?category=${encodeURIComponent(cat)}`}
                  className="rounded-full border border-slate-200 bg-white px-3 py-1 font-medium text-slate-700 hover:border-indigo-300 hover:text-indigo-600 transition-colors"
                >
                  {cat}
                </Link>
              ))}
            </div>
          </div>
        </div>
      </section>

      {/* How it works */}
      <section id="nasil-calisir" className="py-16 bg-slate-50">
        <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <div className="text-center max-w-2xl mx-auto mb-12">
            <h2 className="text-2xl font-bold text-slate-900 sm:text-3xl">FotoAL Nasıl Çalışır?</h2>
            <p className="mt-2 text-slate-600">İster randevu alın, ister doğrudan dükkâna gidin; fotoğraflarınız güvende.</p>
          </div>

          <div className="grid grid-cols-1 gap-8 md:grid-cols-3">
            <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
              <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600 mb-4">
                <MapPin className="h-5 w-5" />
              </div>
              <h3 className="text-lg font-semibold text-slate-900">1. Stüdyo Seç & Randevu Al</h3>
              <p className="mt-2 text-sm text-slate-600">İl ve ilçenize göre en iyi fotoğrafçıları inceleyin, hizmet ve fiyatları görün, uygun saate randevu alın.</p>
            </div>

            <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
              <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600 mb-4">
                <Camera className="h-5 w-5" />
              </div>
              <h3 className="text-lg font-semibold text-slate-900">2. Çekim & Hızlı Teslimat</h3>
              <p className="mt-2 text-sm text-slate-600">Çekim sonrası fotoğrafçınız fotoğraflarınızı doğrudan FotoAL hesabınıza yükler. Randevusuz gitseniz bile telefonunuzla eşleşir.</p>
            </div>

            <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
              <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-amber-50 text-amber-600 mb-4">
                <FolderHeart className="h-5 w-5" />
              </div>
              <h3 className="text-lg font-semibold text-slate-900">3. Fotoğraf Kasam'da Sakla</h3>
              <p className="mt-2 text-sm text-slate-600">Farklı fotoğrafçılardan aldığınız tüm dijital fotoğraflar tek bir kişisel arşivde toplanır. İstediğiniz zaman indirin veya baskı isteyin.</p>
            </div>
          </div>
        </div>
      </section>

      {/* Fotoğraf Kasam & Photographer CTA */}
      <section id="fotograf-kasam" className="py-16 bg-white border-t border-slate-200">
        <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8 grid grid-cols-1 gap-8 lg:grid-cols-2">
          <div className="rounded-2xl bg-slate-900 p-8 text-white flex flex-col justify-between">
            <div>
              <div className="inline-flex items-center gap-2 rounded-full bg-white/10 px-3 py-1 text-xs font-medium text-indigo-300 mb-4">
                <ShieldCheck className="h-4 w-4" /> Kişisel Güvenli Arşiv
              </div>
              <h3 className="text-2xl font-bold">Fotoğraf Kasam</h3>
              <p className="mt-3 text-slate-300 text-sm leading-relaxed">
                Fotoğraflarınız herkese açık linklerle değil, yalnızca sizin doğruladığınız FotoAL hesabınıza özel imzalı bağlantılarla sunulur.
              </p>
            </div>
            <div className="mt-6">
              <Link to="/kasam" className="inline-flex items-center gap-2 rounded-xl bg-indigo-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-indigo-500 transition-colors">
                Fotoğraf Kasam'a Git <ArrowRight className="h-4 w-4" />
              </Link>
            </div>
          </div>

          <div className="rounded-2xl border border-slate-200 bg-slate-50 p-8 flex flex-col justify-between">
            <div>
              <div className="inline-flex items-center gap-2 rounded-full bg-indigo-100 px-3 py-1 text-xs font-medium text-indigo-700 mb-4">
                <CalendarCheck className="h-4 w-4" /> Stüdyolar İçin SaaS
              </div>
              <h3 className="text-2xl font-bold text-slate-900">Fotoğrafçı mısınız?</h3>
              <p className="mt-3 text-slate-600 text-sm leading-relaxed">
                Dijital mağazanızı açın, randevularınızı ve baskı siparişlerinizi yönetin, dükkâna gelen müşterilerinize tek tıkla dijital teslimat yapın.
              </p>
            </div>
            <div className="mt-6">
              <Link to="/kayit?role=PhotographerOwner" className="inline-flex items-center gap-2 rounded-xl bg-slate-900 px-5 py-2.5 text-sm font-semibold text-white hover:bg-slate-800 transition-colors">
                Ücretsiz Stüdyo Aç <ArrowRight className="h-4 w-4" />
              </Link>
            </div>
          </div>
        </div>
      </section>

      {/* Footer */}
      <footer className="mt-auto border-t border-slate-200 bg-white py-8">
        <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8 flex flex-col sm:flex-row items-center justify-between gap-4 text-sm text-slate-500">
          <div>© {new Date().getFullYear()} FotoAL. Tüm hakları saklıdır.</div>
          <div className="flex flex-wrap gap-6">
            <a href="#" className="hover:text-slate-900">Hakkımızda</a>
            <a href="#" className="hover:text-slate-900">İletişim</a>
            <a href="#" className="hover:text-slate-900">Gizlilik</a>
            <a href="#" className="hover:text-slate-900">KVKK</a>
            <a href="#" className="hover:text-slate-900">Kullanım Koşulları</a>
          </div>
        </div>
      </footer>
    </div>
  );
};
