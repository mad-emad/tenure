import type { ComboboxOption } from "@/components/shared/combobox";
import { CompleteSetupRequestCurrency } from "@/lib/api/generated/model/completeSetupRequestCurrency";
import { formatCurrencyName } from "@/lib/format";

/** Every code the server accepts, from the contract (08-self-hosting.md §6.2), in code order. */
export const currencyCodes = Object.values(CompleteSetupRequestCurrency);

/** "US Dollar (USD)": searchable by name and by code. */
export const currencyOptions: ComboboxOption[] = currencyCodes.map((code) => ({
  value: code,
  label: `${formatCurrencyName(code)} (${code})`,
}));
