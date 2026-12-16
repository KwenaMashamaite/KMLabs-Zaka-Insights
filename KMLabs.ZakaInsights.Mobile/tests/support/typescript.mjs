import { registerHooks } from 'node:module';

// Resolve extensionless TypeScript imports the same way the mobile bundler does.
registerHooks({
  resolve(specifier, context, nextResolve) {
    try {
      return nextResolve(specifier, context);
    } catch (error) {
      if (error.code !== 'ERR_MODULE_NOT_FOUND' || !specifier.startsWith('.') || /\.[a-z0-9]+$/i.test(specifier)) {
        throw error;
      }
      return nextResolve(specifier + '.ts', context);
    }
  },
});
