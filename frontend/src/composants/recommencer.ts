import { createContext } from 'react'

/** Action « Recommencer la démo », donnée par Demo aux pages. Null hors démo. */
export const Recommencer = createContext<(() => void) | null>(null)
