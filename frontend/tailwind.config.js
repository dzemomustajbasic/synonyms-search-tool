/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  theme: {
    extend: {
      colors: {
        navy: {
          950: '#0a0e1a',
          900: '#0f1419',
          850: '#121a27',
          800: '#151d2e',
        },
      },
      boxShadow: {
        card:
          '0 4px 24px -4px rgba(0, 0, 0, 0.55), 0 0 0 1px rgba(148, 163, 184, 0.1), 0 0 48px -16px rgba(124, 58, 237, 0.18)',
        'card-hover':
          '0 8px 32px -6px rgba(0, 0, 0, 0.6), 0 0 0 1px rgba(167, 139, 250, 0.2), 0 0 56px -12px rgba(59, 130, 246, 0.22)',
        'btn-glow':
          '0 4px 20px -2px rgba(124, 58, 237, 0.45), 0 2px 8px -2px rgba(37, 99, 235, 0.35)',
        'btn-glow-hover':
          '0 6px 28px -2px rgba(167, 139, 250, 0.55), 0 4px 12px -2px rgba(96, 165, 250, 0.45)',
      },
      backgroundImage: {
        'gradient-accent': 'linear-gradient(135deg, #6d28d9 0%, #1d4ed8 100%)',
        'gradient-accent-hover':
          'linear-gradient(135deg, #8b5cf6 0%, #3b82f6 100%)',
        'gradient-page':
          'radial-gradient(ellipse 100% 70% at 50% -15%, rgba(124, 58, 237, 0.1), transparent), radial-gradient(ellipse 60% 45% at 100% 0%, rgba(37, 99, 235, 0.06), transparent), linear-gradient(180deg, #020617 0%, #0f172a 100%)',
      },
    },
  },
  plugins: [],
}
