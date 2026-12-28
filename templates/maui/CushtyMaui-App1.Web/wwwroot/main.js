import { dotnet } from './_framework/dotnet.js';

// Not dotnet.run(): that ends .NET as soon as Main returns, and the app with it.
const { runMain } = await dotnet.create();
await runMain();
