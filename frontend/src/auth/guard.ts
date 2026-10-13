import { ApiError, type PanelApi } from '../api/PanelApi';

/** هر 401 از هر Endpoint ← خروج و رفتن به صفحهٔ ورود (معیار پذیرش ۶). */
export function withAuthGuard(api: PanelApi, onUnauthorized: () => void): PanelApi {
  const wrap = <O extends object>(group: O): O =>
    new Proxy(group, {
      get(target, prop, receiver) {
        const value = Reflect.get(target, prop, receiver);
        if (typeof value !== 'function') return value;
        return async (...args: unknown[]) => {
          try {
            return await (value as (...a: unknown[]) => Promise<unknown>).apply(target, args);
          } catch (e) {
            if (e instanceof ApiError && e.status === 401 && !(group === api.auth && prop === 'login')) onUnauthorized();
            throw e;
          }
        };
      },
    });
  return Object.fromEntries(Object.entries(api).map(([k, g]) => [k, wrap(g as object)])) as unknown as PanelApi;
}
