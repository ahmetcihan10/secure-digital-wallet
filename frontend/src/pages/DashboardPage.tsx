import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Check,
  Copy,
  KeyRound,
  LogOut,
  PlusCircle,
  RefreshCw,
  Shield,
  ShieldAlert,
  ShieldCheck,
  Snowflake,
  Wallet as WalletIcon,
} from 'lucide-react';
import { walletsApi } from '../api/walletsApi';
import { ErrorAlert } from '../components/ErrorAlert';
import { useAuth } from '../context/AuthContext';
import type { CurrencyCode, ParsedApiError, WalletResponse, WalletStatus } from '../types/api';
import { parseApiError } from '../utils/errorParser';

const CURRENCIES: CurrencyCode[] = ['TRY', 'USD', 'EUR'];

function formatBalance(amount: number, currency: CurrencyCode): string {
  const formatted = new Intl.NumberFormat('tr-TR', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 4,
  }).format(amount);
  return `${formatted} ${currency}`;
}

function statusBadgeStyle(status: WalletStatus): string {
  switch (status) {
    case 'Active':
      return 'border-emerald-500/40 bg-emerald-500/15 text-emerald-300';
    case 'Frozen':
      return 'border-red-500/40 bg-red-500/15 text-red-300';
    case 'Closed':
      return 'border-slate-600 bg-slate-800 text-slate-300';
  }
}

function statusLabel(status: WalletStatus): string {
  switch (status) {
    case 'Active':
      return 'Active';
    case 'Frozen':
      return 'Frozen';
    case 'Closed':
      return 'Closed';
  }
}

export function DashboardPage() {
  const { user, isAdmin, logout } = useAuth();
  const navigate = useNavigate();

  const [wallets, setWallets] = useState<WalletResponse[]>([]);
  const [loadingWallets, setLoadingWallets] = useState(true);
  const [walletsError, setWalletsError] = useState<ParsedApiError | null>(null);

  const [selectedCurrency, setSelectedCurrency] = useState<CurrencyCode>('TRY');
  const [creatingWallet, setCreatingWallet] = useState(false);
  const [createError, setCreateError] = useState<ParsedApiError | null>(null);

  const [copiedKey, setCopiedKey] = useState<string | null>(null);

  const [adminWalletId, setAdminWalletId] = useState('');
  const [adminBusy, setAdminBusy] = useState<'freeze' | 'activate' | null>(null);
  const [adminError, setAdminError] = useState<ParsedApiError | null>(null);
  const [adminResult, setAdminResult] = useState<WalletResponse | null>(null);

  const fetchWallets = useCallback(async () => {
    setLoadingWallets(true);
    setWalletsError(null);
    try {
      const data = await walletsApi.getMyWallets();
      setWallets(data);
    } catch (err) {
      setWalletsError(parseApiError(err));
    } finally {
      setLoadingWallets(false);
    }
  }, []);

  useEffect(() => {
    void fetchWallets();
  }, [fetchWallets]);

  async function handleCreateWallet(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setCreateError(null);
    setCreatingWallet(true);

    try {
      const created = await walletsApi.createWallet({ currency: selectedCurrency });
      setWallets((prev) => [...prev, created]);
    } catch (err) {
      setCreateError(parseApiError(err));
    } finally {
      setCreatingWallet(false);
    }
  }

  async function handleCopy(key: string, value: string) {
    try {
      await navigator.clipboard.writeText(value);
      setCopiedKey(key);
      window.setTimeout(() => {
        setCopiedKey((current) => (current === key ? null : current));
      }, 1600);
    } catch {
      // Pano erişimi engellendiyse sessiz geç.
    }
  }

  async function handleAdminAction(action: 'freeze' | 'activate') {
    const trimmedId = adminWalletId.trim();
    if (!trimmedId) {
      setAdminError({
        title: 'Eksik Bilgi',
        message: 'Lütfen işlem yapılacak cüzdanın UUID kimliğini girin.',
        fieldErrors: {},
      });
      return;
    }

    setAdminError(null);
    setAdminResult(null);
    setAdminBusy(action);

    try {
      const updated =
        action === 'freeze'
          ? await walletsApi.freezeWallet(trimmedId)
          : await walletsApi.activateWallet(trimmedId);
      setAdminResult(updated);
      await fetchWallets();
    } catch (err) {
      setAdminError(parseApiError(err));
    } finally {
      setAdminBusy(null);
    }
  }

  async function handleLogout() {
    await logout();
    navigate('/login', { replace: true });
  }

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100">
      <header className="border-b border-slate-800 bg-slate-900/80">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-4 px-4 py-4 sm:px-6">
          <div className="flex items-center gap-3">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-sky-500/15 text-sky-400">
              <ShieldCheck className="h-5 w-5" />
            </div>
            <div>
              <h1 className="text-base font-semibold text-white">Güvenli Dijital Cüzdan</h1>
              <p className="text-xs text-slate-400">Cüzdan Yönetim Paneli</p>
            </div>
          </div>

          <div className="flex items-center gap-4">
            {user && (
              <div className="flex items-center gap-3 text-right">
                <div>
                  <p className="text-sm font-medium text-white">{user.fullName}</p>
                  <p className="text-xs text-slate-400">{user.email}</p>
                </div>
                <span
                  className={
                    isAdmin
                      ? 'rounded-full border border-amber-500/40 bg-amber-500/15 px-2.5 py-0.5 text-xs font-medium text-amber-300'
                      : 'rounded-full border border-sky-500/40 bg-sky-500/15 px-2.5 py-0.5 text-xs font-medium text-sky-300'
                  }
                >
                  {user.role}
                </span>
              </div>
            )}

            <button
              type="button"
              onClick={handleLogout}
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-xs font-medium text-slate-200 hover:bg-slate-700"
            >
              <LogOut className="h-3.5 w-3.5" />
              Çıkış Yap
            </button>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-6xl space-y-6 px-4 py-8 sm:px-6">
        <section className="rounded-2xl border border-slate-800 bg-slate-900/70 p-6">
          <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-2">
              <PlusCircle className="h-5 w-5 text-sky-400" />
              <h2 className="text-base font-semibold text-white">Yeni Cüzdan Oluştur</h2>
            </div>
            <p className="text-xs text-slate-400">Her para biriminde en fazla 1 kişisel cüzdan açılabilir.</p>
          </div>

          <form onSubmit={handleCreateWallet} className="flex flex-wrap items-end gap-3">
            <div className="w-full sm:w-52">
              <label htmlFor="currency" className="mb-1.5 block text-xs font-medium text-slate-300">
                Para Birimi
              </label>
              <select
                id="currency"
                value={selectedCurrency}
                onChange={(e) => setSelectedCurrency(e.target.value as CurrencyCode)}
                className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2.5 text-sm text-white focus:border-sky-500 focus:outline-none focus:ring-1 focus:ring-sky-500"
              >
                {CURRENCIES.map((code) => (
                  <option key={code} value={code}>
                    {code}
                  </option>
                ))}
              </select>
            </div>

            <button
              type="submit"
              disabled={creatingWallet}
              className="inline-flex items-center gap-2 rounded-lg bg-sky-600 px-4 py-2.5 text-sm font-medium text-white hover:bg-sky-500 disabled:cursor-not-allowed disabled:opacity-60"
            >
              <PlusCircle className="h-4 w-4" />
              {creatingWallet ? 'Oluşturuluyor...' : 'Cüzdan Oluştur'}
            </button>
          </form>

          {createError && (
            <div className="mt-4">
              <ErrorAlert error={createError} />
            </div>
          )}
        </section>

        <section className="rounded-2xl border border-slate-800 bg-slate-900/70 p-6">
          <div className="mb-5 flex items-center justify-between gap-3">
            <div className="flex items-center gap-2">
              <WalletIcon className="h-5 w-5 text-sky-400" />
              <h2 className="text-base font-semibold text-white">Cüzdanlarım</h2>
            </div>

            <button
              type="button"
              onClick={() => void fetchWallets()}
              disabled={loadingWallets}
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-700 bg-slate-800/80 px-3 py-1.5 text-xs font-medium text-slate-300 hover:bg-slate-700 disabled:opacity-60"
            >
              <RefreshCw className="h-3.5 w-3.5" />
              Yenile
            </button>
          </div>

          {walletsError && (
            <div className="mb-4">
              <ErrorAlert error={walletsError} />
            </div>
          )}

          {loadingWallets ? (
            <p className="py-8 text-center text-sm text-slate-400">Cüzdanlar yükleniyor...</p>
          ) : wallets.length === 0 ? (
            <div className="rounded-xl border border-dashed border-slate-700 bg-slate-950/60 px-6 py-10 text-center">
              <p className="text-sm font-medium text-slate-300">Henüz bir cüzdanınız bulunmuyor.</p>
              <p className="mt-1 text-xs text-slate-500">
                Yukarıdaki formdan TRY, USD veya EUR cinsinden ilk cüzdanınızı oluşturabilirsiniz.
              </p>
            </div>
          ) : (
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
              {wallets.map((wallet) => {
                const numberCopyKey = `num:${wallet.id}`;
                const idCopyKey = `id:${wallet.id}`;
                return (
                  <div
                    key={wallet.id}
                    className="flex flex-col justify-between rounded-xl border border-slate-800 bg-slate-950/90 p-5"
                  >
                    <div>
                      <div className="flex items-start justify-between gap-2">
                        <div className="flex items-center gap-2">
                          <span className="rounded-md bg-slate-800 px-2 py-0.5 text-xs font-semibold text-sky-300">
                            {wallet.currency}
                          </span>
                          {wallet.isSystemWallet && (
                            <span className="rounded-md border border-indigo-500/40 bg-indigo-500/15 px-2 py-0.5 text-xs font-medium text-indigo-300">
                              Sistem Cüzdanı
                            </span>
                          )}
                        </div>
                        <span
                          className={`rounded-full border px-2.5 py-0.5 text-xs font-medium ${statusBadgeStyle(wallet.status)}`}
                        >
                          {statusLabel(wallet.status)}
                        </span>
                      </div>

                      <p className="mt-4 text-2xl font-semibold tracking-tight text-white">
                        {formatBalance(wallet.balance, wallet.currency)}
                      </p>
                    </div>

                    <div className="mt-5 space-y-2 border-t border-slate-800 pt-3">
                      <div className="flex items-center justify-between gap-2">
                        <span className="truncate font-mono text-xs text-slate-300">
                          {wallet.walletNumber}
                        </span>
                        <button
                          type="button"
                          onClick={() => void handleCopy(numberCopyKey, wallet.walletNumber)}
                          className="inline-flex shrink-0 items-center gap-1 rounded-md border border-slate-700 bg-slate-900 px-2 py-1 text-xs text-slate-300 hover:bg-slate-800"
                          title="Cüzdan numarasını kopyala"
                        >
                          {copiedKey === numberCopyKey ? (
                            <>
                              <Check className="h-3.5 w-3.5 text-emerald-400" />
                              <span className="text-emerald-300">Kopyalandı</span>
                            </>
                          ) : (
                            <>
                              <Copy className="h-3.5 w-3.5" />
                              <span>No</span>
                            </>
                          )}
                        </button>
                      </div>

                      <div className="flex items-center justify-between gap-2">
                        <span className="truncate font-mono text-[11px] text-slate-500" title={wallet.id}>
                          ID: {wallet.id}
                        </span>
                        <button
                          type="button"
                          onClick={() => void handleCopy(idCopyKey, wallet.id)}
                          className="inline-flex shrink-0 items-center gap-1 rounded-md border border-slate-800 bg-slate-900 px-2 py-1 text-[11px] text-slate-400 hover:bg-slate-800 hover:text-slate-200"
                          title="Cüzdan UUID kimliğini kopyala"
                        >
                          {copiedKey === idCopyKey ? (
                            <Check className="h-3 w-3 text-emerald-400" />
                          ) : (
                            <KeyRound className="h-3 w-3" />
                          )}
                          <span>{copiedKey === idCopyKey ? 'Kopyalandı' : 'ID'}</span>
                        </button>
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </section>

        {isAdmin && (
          <section className="rounded-2xl border border-amber-500/30 bg-slate-900/80 p-6">
            <div className="mb-4 flex items-center gap-2">
              <Shield className="h-5 w-5 text-amber-400" />
              <div>
                <h2 className="text-base font-semibold text-white">Mini Admin Kontrolü</h2>
                <p className="text-xs text-slate-400">
                  Cüzdan UUID kimliği ile dondurma (Freeze) veya aktifleştirme (Activate) işlemi yapın.
                </p>
              </div>
            </div>

            <div className="flex flex-wrap items-end gap-3">
              <div className="min-w-[260px] flex-1">
                <label htmlFor="adminWalletId" className="mb-1.5 block text-xs font-medium text-slate-300">
                  Cüzdan ID (UUID)
                </label>
                <input
                  id="adminWalletId"
                  type="text"
                  value={adminWalletId}
                  onChange={(e) => setAdminWalletId(e.target.value)}
                  placeholder="01950000-0000-7000-8000-000000000010"
                  className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3.5 py-2.5 font-mono text-sm text-white placeholder-slate-500 focus:border-amber-500 focus:outline-none focus:ring-1 focus:ring-amber-500"
                />
              </div>

              <button
                type="button"
                disabled={adminBusy !== null}
                onClick={() => void handleAdminAction('freeze')}
                className="inline-flex items-center gap-1.5 rounded-lg bg-red-600/90 px-4 py-2.5 text-sm font-medium text-white hover:bg-red-500 disabled:cursor-not-allowed disabled:opacity-60"
              >
                <Snowflake className="h-4 w-4" />
                {adminBusy === 'freeze' ? 'İşleniyor...' : 'Dondur (Freeze)'}
              </button>

              <button
                type="button"
                disabled={adminBusy !== null}
                onClick={() => void handleAdminAction('activate')}
                className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-600/90 px-4 py-2.5 text-sm font-medium text-white hover:bg-emerald-500 disabled:cursor-not-allowed disabled:opacity-60"
              >
                <ShieldAlert className="h-4 w-4" />
                {adminBusy === 'activate' ? 'İşleniyor...' : 'Aktifleştir (Activate)'}
              </button>
            </div>

            {adminResult && (
              <div className="mt-4 rounded-lg border border-emerald-500/40 bg-emerald-950/60 px-4 py-3 text-sm text-emerald-200">
                Cüzdan güncellendi:{' '}
                <span className="font-mono font-semibold text-white">{adminResult.walletNumber}</span> — Yeni
                durum: <span className="font-semibold text-emerald-300">{adminResult.status}</span>
              </div>
            )}

            {adminError && (
              <div className="mt-4">
                <ErrorAlert error={adminError} />
              </div>
            )}
          </section>
        )}
      </main>
    </div>
  );
}
