import React, { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { MapPin, Search, ArrowRight, Camera } from 'lucide-react';
import { apiFetch } from '../services/api';

interface StoreCard {
  id: string;
  name: string;
  slug: string;
  description?: string;
  cityName: string;
  districtName: string;
  categories: string[];
}

interface District { id: number; name: string; }
interface City { id: number; name: string; districts: District[]; }

export const ExplorePage: React.FC = () => {
  const [searchParams, setSearchParams] = useSearchParams();
  const [cities, setCities] = useState<City[]>([]);
  const [stores, setStores] = useState<StoreCard[]>([]);
  const [loading, setLoading] = useState(true);

  const cityId = searchParams.get('cityId') || '';
  const districtId = searchParams.get('districtId') || '';
  const category = searchParams.get('category') || '';
  const q = searchParams.get('q') || '';

  useEffect(() => {
    apiFetch<City[]>('/stores/cities').then(setCities).catch(() => {});
  }, []);

  useEffect(() => {
    setLoading(true);
    const params = new URLSearchParams();
    if (cityId) params.set('cityId', cityId);
    if (districtId) params.set('districtId', districtId);
    if (category) params.set('category', category);
    if (q) params.set('q', q);

    apiFetch<{ items: StoreCard[] }>(`/stores?${params.toString()}`)
      .then(res => setStores(res.items))
      .catch(() => setStores([]))
      .finally(() => setLoading(false));
  }, [cityId, districtId, category, q]);

  const selectedCity = cities.find(c => String(c.id) === cityId);

  const updateFilter = (key: string, val: string) => {
    const next = new URLSearchParams(searchParams);
    if (val) next.set(key, val);
    else next.delete(key);
    if (key === 'cityId') next.delete('districtId');
    setSearchParams(next);
  };

  return (
    <div className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div className="mb-8">
        <h1 className="text-3xl font-bold text-slate-900">Fotoğrafçı Keşfet</h1>
        <p className="mt-1 text-slate-600">İl, ilçe ve hizmet türüne göre size en yakın stüdyoyu bulun.</p>
      </div>

      {/* Filters */}
      <div className="mb-8 grid grid-cols-1 gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:grid-cols-4">
        <select
          value={cityId}
          onChange={e => updateFilter('cityId', e.target.value)}
          className="rounded-xl border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-sm"
        >
          <option value="">Tüm İller</option>
          {cities.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
        </select>

        <select
          value={districtId}
          onChange={e => updateFilter('districtId', e.target.value)}
          disabled={!selectedCity}
          className="rounded-xl border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-sm disabled:opacity-50"
        >
          <option value="">Tüm İlçeler</option>
          {selectedCity?.districts.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}
        </select>

        <select
          value={category}
          onChange={e => updateFilter('category', e.target.value)}
          className="rounded-xl border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-sm"
        >
          <option value="">Tüm Hizmetler</option>
          {['Biyometrik', 'Vesikalık', 'Portre', 'Aile', 'Düğün / Nişan'].map(c => (
            <option key={c} value={c}>{c}</option>
          ))}
        </select>

        <div className="relative">
          <Search className="absolute left-3 top-3 h-4 w-4 text-slate-400" />
          <input
            type="text"
            value={q}
            onChange={e => updateFilter('q', e.target.value)}
            placeholder="Stüdyo adı ara..."
            className="w-full rounded-xl border border-slate-200 bg-slate-50 pl-9 pr-3 py-2.5 text-sm"
          />
        </div>
      </div>

      {/* Results */}
      {loading ? (
        <div className="grid grid-cols-1 gap-6 md:grid-cols-3">
          {[1, 2, 3].map(i => (
            <div key={i} className="h-56 animate-pulse rounded-2xl bg-slate-200" />
          ))}
        </div>
      ) : stores.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
          <Camera className="mx-auto h-10 w-10 text-slate-400" />
          <h3 className="mt-3 text-base font-semibold text-slate-900">Sonuç bulunamadı</h3>
          <p className="mt-1 text-sm text-slate-500">Filtreleri temizleyerek tekrar deneyebilirsiniz.</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
          {stores.map(store => (
            <div key={store.id} className="flex flex-col justify-between rounded-2xl border border-slate-200 bg-white p-6 shadow-sm hover:shadow-md transition-shadow">
              <div>
                <div className="flex items-start justify-between gap-2">
                  <h2 className="text-lg font-bold text-slate-900">{store.name}</h2>
                </div>
                <div className="mt-1 flex items-center gap-1 text-xs font-medium text-slate-500">
                  <MapPin className="h-3.5 w-3.5 text-indigo-500" />
                  {store.districtName}, {store.cityName}
                </div>
                <p className="mt-3 text-sm text-slate-600 line-clamp-2">
                  {store.description || 'Profesyonel fotoğrafçılık hizmetleri.'}
                </p>
                <div className="mt-4 flex flex-wrap gap-1.5">
                  {store.categories.map(cat => (
                    <span key={cat} className="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-medium text-slate-700">
                      {cat}
                    </span>
                  ))}
                </div>
              </div>

              <div className="mt-6 pt-4 border-t border-slate-100">
                <Link
                  to={`/fotografci/${store.slug}`}
                  className="inline-flex w-full items-center justify-center gap-2 rounded-xl bg-indigo-50 px-4 py-2.5 text-sm font-semibold text-indigo-700 hover:bg-indigo-100 transition-colors"
                >
                  Mağazayı Görüntüle <ArrowRight className="h-4 w-4" />
                </Link>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
};
