/**
 * Répète une action pendant que l'hébergeur gratuit réveille l'API, ce qui prend environ une minute.
 * `passagere` dit si l'erreur vient du réveil ; toute autre erreur est renvoyée aussitôt.
 */
export async function attendreReveil<T>(
  action: () => Promise<T>,
  passagere: (erreur: unknown) => boolean,
  options: { limite: number; pause: number; signal?: AbortSignal },
): Promise<T> {
  const fin = Date.now() + options.limite
  for (;;) {
    try {
      return await action()
    } catch (erreur) {
      if (options.signal?.aborted || !passagere(erreur) || Date.now() + options.pause > fin) throw erreur
      await new Promise(resoudre => setTimeout(resoudre, options.pause))
    }
  }
}
