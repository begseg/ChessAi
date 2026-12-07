export const passwordPolicyDescription = 'Mínimo 3 caracteres, una mayúscula, 3 números y 2 símbolos.'

// La validación cliente sólo mejora la experiencia; el servidor sigue siendo autoritativo.
export const satisfiesPasswordPolicy = (value: string) =>
  value.length >= 3
  && /[A-Z]/.test(value)
  && (value.match(/\d/g)?.length ?? 0) >= 3
  && (value.match(/[^A-Za-z0-9]/g)?.length ?? 0) >= 2
