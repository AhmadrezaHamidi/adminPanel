import type { Effect, ScopeType } from '../api/types';

/** همان قواعد EffectivePermissions سمت سرور: Allow که منبع را پوشش دهد و هیچ Deny آن را پوشش ندهد. */
export interface Grant { key: string; effect: Effect; scopeType: ScopeType; scopeId?: string | null }
export interface Resource { branchCode?: string | null; companyId?: string | number | null }

const covers = (g: Grant, r: Resource): boolean =>
  g.scopeType === 0 ||
  (g.scopeType === 1 && r.branchCode != null && r.branchCode === g.scopeId) ||
  (g.scopeType === 2 && r.companyId != null && String(r.companyId) === g.scopeId);

const same = (a: string, b: string) => a.toLowerCase() === b.toLowerCase();

export function can(grants: Grant[], key: string, resource: Resource = {}): boolean {
  return grants.some((g) => g.effect === 1 && same(g.key, key) && covers(g, resource)) &&
    !grants.some((g) => g.effect === 2 && same(g.key, key) && covers(g, resource));
}

export function hasAnywhere(grants: Grant[], key: string): boolean {
  return grants.some((g) => g.effect === 1 && same(g.key, key)) &&
    !grants.some((g) => g.effect === 2 && same(g.key, key) && g.scopeType === 0);
}

/** آیا این منبع در دامنهٔ کلید است؟ (برای فیلتر لیست‌ها) */
export const inScope = can;
