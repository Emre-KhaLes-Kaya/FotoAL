import React, { useEffect, useState } from 'react';
import { Shield, Store, Users, Calendar, FolderHeart } from 'lucide-react';
import { apiFetch } from '../services/api';

export const AdminDashboard: React.FC = () => {
  const [overview, setOverview] = useState<any>(null);
  const [stores, setStores] = useState<any[]>([]);

  const load = () => {
    apiFetch('/admin/overview').then(setOverview).catch(() => {});
    apiFetch<any[]>('/admin/stores').then(setStores).catch(() => {});
  };

  useEffect(() => { load(); }, []);

  const toggleActive = async (id: string) => {
    await apiFetch(`/admin/stores/${id}/toggle-active`, { method: 'PATCH' });
    load();
  };

  return (
    <div className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <h1 className="text-3xl font-bold text-slate-900 flex items-center gap-2.5 mb-8">
        <Shield className="h-8 w-8 text-amber-600" /> Platform Yöneticisi Paneli
      </h1>

      {overview && (
        <div className="grid grid-cols-2 md:grid-cols-4 gap-4 mb-8">
          <div className="rounded-2xl border border-slate-200 bg-white p-5">
            <div className="text-xs text-slate-500 flex items-center gap-1"><Users className="h-4 w-4" /> Kullanıcılar</div>
            <div className="mt-1 text-2xl font-bold text-slate-900">{overview.totalUsers}</div>
          </div>
          <div className="rounded-2xl border border-slate-200 bg-white p-5">
            <div className="text-xs text-slate-500 flex items-center gap-1"><Store className="h-4 w-4" /> Mağazalar</div>
            <div className="mt-1 text-2xl font-bold text-slate-900">{overview.totalStores}</div>
          </div>
          <div className="rounded-2xl border border-slate-200 bg-white p-5">
            <div className="text-xs text-slate-500 flex items-center gap-1"><Calendar className="h-4 w-4" /> Randevular</div>
            <div className="mt-1 text-2xl font-bold text-slate-900">{overview.totalAppointments}</div>
          </div>
          <div className="rounded-2xl border border-slate-200 bg-white p-5">
            <div className="text-xs text-slate-500 flex items-center gap-1"><FolderHeart className="h-4 w-4" /> Teslimatlar</div>
            <div className="mt-1 text-2xl font-bold text-slate-900">{overview.totalDeliveries}</div>
          </div>
        </div>
      )}

      <div className="rounded-2xl border border-slate-200 bg-white p-6">
        <h2 className="text-lg font-bold text-slate-900 mb-4">Kayıtlı Fotoğrafçı Mağazaları</h2>
        <div className="space-y-3">
          {stores.map(s => (
            <div key={s.id} className="flex items-center justify-between rounded-xl border border-slate-100 bg-slate-50 p-4">
              <div>
                <div className="font-bold text-slate-900">{s.name}</div>
                <div className="text-xs text-slate-500">{s.district}, {s.city} • /{s.slug}</div>
              </div>
              <button
                onClick={() => toggleActive(s.id)}
                className={`rounded-lg px-3 py-1.5 text-xs font-semibold ${s.isActive ? 'bg-emerald-100 text-emerald-800' : 'bg-red-100 text-red-800'}`}
              >
                {s.isActive ? 'Aktif (Pasif Yap)' : 'Pasif (Aktif Yap)'}
              </button>
            </div>
          ))}
        </div>
      </div>

      <div className="mt-8 rounded-2xl border border-slate-200 bg-white p-6">
        <h2 className="text-lg font-bold text-slate-900 mb-4">Giriş / Çıkış ve Sistem Kayıtları (Audit Logs)</h2>
        <div className="space-y-2 max-h-80 overflow-y-auto">
          {auditLogs.map(log => (
            <div key={log.id} className="flex items-center justify-between rounded-xl border border-slate-100 bg-slate-50 px-4 py-2.5 text-xs">
              <div>
                <span className="font-bold text-indigo-700">{log.action}</span>
                <span className="ml-2 text-slate-600">{log.details}</span>
              </div>
              <span className="text-slate-400">{new Date(log.createdAt).toLocaleString('tr-TR')}</span>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
};
