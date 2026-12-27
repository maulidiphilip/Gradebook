// Small line icons drawn in SVG, so no icon library is needed.
const paths = {
  home: "M3 11.5 12 4l9 7.5M5.5 10v10h13V10",
  marks: "M4 20h4L19 9l-4-4L4 16v4zM13.5 6.5l4 4",
  results: "M5 20V11M12 20V4M19 20v-6",
  students: "M2 9l10-5 10 5-10 5L2 9zM6 11.5V17c3 2.5 9 2.5 12 0v-5.5",
  teachers: "M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM2 21c0-4 3-6 7-6s7 2 7 6M17 4a4 4 0 0 1 0 7M18 15c2.5.5 4 2.5 4 6",
  promote: "M12 20V5M6 11l6-6 6 6",
  account: "M6 11h12v10H6zM9 11V7a3 3 0 0 1 6 0v4",
  logout: "M10 4H4v16h6M15 8l4 4-4 4M19 12H9",
  menu: "M4 6h16M4 12h16M4 18h16",
  download: "M12 4v11M7 11l5 5 5-5M5 20h14",
  plus: "M12 5v14M5 12h14",
  check: "M5 12.5l4.5 4.5L19 7.5",
};

export type IconName = keyof typeof paths;

export function Icon({ name, size = 20 }: { name: IconName; size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor"
      strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d={paths[name]} />
    </svg>
  );
}
