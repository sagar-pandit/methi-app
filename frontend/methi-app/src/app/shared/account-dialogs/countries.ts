export interface Country {
  name: string;
  dialCode: string;
  /** A picture in `public/flags/`. */
  flag: string;
  /** What a mobile number looks like, without the dial code. */
  mobile: RegExp;
}

/** The first one is chosen when the dialog opens. */
export const countries: Country[] = [
  { name: 'India', dialCode: '+91', flag: 'in', mobile: /^[6-9]\d{9}$/ },
  { name: 'United Arab Emirates', dialCode: '+971', flag: 'ae', mobile: /^5\d{8}$/ },
  { name: 'United Kingdom', dialCode: '+44', flag: 'gb', mobile: /^7\d{9}$/ },
  { name: 'United States', dialCode: '+1', flag: 'us', mobile: /^[2-9]\d{2}[2-9]\d{6}$/ },
];
