export default {content: [
  './index.html',
  './src/**/*.{js,ts,jsx,tsx}'
],
  theme: {
    extend: {
      fontFamily: {
        sans: ['Inter', 'system-ui', 'sans-serif'],
        mono: ['"JetBrains Mono"', 'Menlo', 'Consolas', 'monospace'],
      },
      colors: {
        wf: {
          bg: '#f5f5f7',
          text: '#1f2933',
          muted: '#9ca3af',
          accent: '#4b5563',
          line: '#d1d5db',
        },
      },
    },
  },
}
