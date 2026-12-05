# Interfața web

React + TypeScript + Vite + Tailwind, componente shadcn/ui (`src/components/ui`, adăugate cu `npx shadcn@latest add <nume>`).

- `npm install` o dată, apoi `npm run dev` (http://localhost:5173). API-ul trebuie pornit separat
  (`dotnet run --project src/Salarii.Api`); cererile `/api` ajung la el prin proxy-ul din `vite.config.ts`.
- `npm run build` verifică tipurile și construiește; `npm run lint` verifică codul.
- Structura: `src/lib` (cererile către API, sesiunea, formatarea), `src/components` (cadrul aplicației),
  `src/pagini` (ecranele).
