/** The cuisines with their own photograph, as Catalog names them. PHOTO-CREDITS.md has the sources. */
export const cuisinesWithPhoto = [
  'North Indian',
  'South Indian',
  'Hyderabadi',
  'Mughlai',
  'Chinese',
  'Italian',
  'Street Food',
  'Desserts',
  'Cafe',
  'Seafood',
  'Gujarati',
  'Rajasthani',
  'Tibetan',
  'Healthy',
];

const files = new Map(cuisinesWithPhoto.map((name) => [name.toLowerCase(), fileName(name)]));

/** The address of a photograph that suits the cuisine, or of food in general. */
export function photoOf(cuisine: string): string {
  return `/cuisines/${files.get(cuisine.toLowerCase()) ?? 'general.webp'}`;
}

function fileName(cuisine: string): string {
  return `${cuisine.toLowerCase().replaceAll(' ', '-')}.webp`;
}
