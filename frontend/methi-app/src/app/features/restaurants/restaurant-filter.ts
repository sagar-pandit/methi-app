import { RestaurantSummary } from './restaurant.models';

export interface RestaurantFilter {
  /** Part of a name or cuisine. */
  text: string;
  /** Empty for every cuisine. */
  cuisine: string;
  openNow: boolean;
}

/** The restaurants that match everything asked for, in the order they came. */
export function filterRestaurants(
  restaurants: RestaurantSummary[],
  { text, cuisine, openNow }: RestaurantFilter,
): RestaurantSummary[] {
  return restaurants.filter(
    (restaurant) =>
      (contains(restaurant.name, text) || contains(restaurant.cuisine, text)) &&
      (!cuisine || isSame(restaurant.cuisine, cuisine)) &&
      (!openNow || restaurant.isOpen),
  );
}

export function contains(whole: string, part: string): boolean {
  return whole.toLowerCase().includes(part.toLowerCase());
}

export function isSame(one: string, other: string): boolean {
  return one.toLowerCase() === other.toLowerCase();
}
