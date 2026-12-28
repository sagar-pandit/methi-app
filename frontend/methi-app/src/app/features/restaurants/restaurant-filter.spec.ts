import { filterRestaurants } from './restaurant-filter';

const dosaCorner = { id: 'a1', name: 'Dosa Corner', cuisine: 'South Indian', isOpen: true };
const nightOwl = { id: 'b2', name: 'Night Owl Noodles', cuisine: 'Chinese', isOpen: false };
const wokRoad = { id: 'c3', name: 'Wok Road', cuisine: 'Chinese', isOpen: true };
const all = [dosaCorner, nightOwl, wokRoad];
const everything = { text: '', cuisine: '', openNow: false };

describe('filterRestaurants', () => {
  it.each([
    ['nothing', {}, all],
    ['part of a name, whatever its case', { text: 'OWL' }, [nightOwl]],
    ['part of a cuisine', { text: 'indian' }, [dosaCorner]],
    ['a cuisine, whatever its case', { cuisine: 'chinese' }, [nightOwl, wokRoad]],
    ['a whole cuisine only', { cuisine: 'Indian' }, []],
    ['open restaurants', { openNow: true }, [dosaCorner, wokRoad]],
    ['all of these together', { text: 'o', cuisine: 'Chinese', openNow: true }, [wokRoad]],
    ['a text that nothing has', { text: 'zzz' }, []],
  ])('keeps the order when asked for %s', (_, changes, expected) => {
    expect(filterRestaurants(all, { ...everything, ...changes })).toEqual(expected);
  });
});
