import { cuisinesWithPhoto, photoOf } from './cuisine-photos';

describe('photoOf', () => {
  it.each(['South Indian', 'south indian', 'SOUTH INDIAN'])(
    'finds the photograph of %s',
    (name) => {
      expect(photoOf(name)).toBe('/cuisines/south-indian.webp');
    },
  );

  it('shows food in general for a cuisine without its own photograph', () => {
    expect(photoOf('Martian')).toBe('/cuisines/general.webp');
  });

  it('gives every listed cuisine its own photograph', () => {
    const photos = cuisinesWithPhoto.map(photoOf);

    expect(new Set(photos).size).toBe(14);
    expect(photos).not.toContain('/cuisines/general.webp');
  });
});
