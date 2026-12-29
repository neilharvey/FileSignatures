using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

#if NET5_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif

namespace FileSignatures
{
    public static partial class FileFormatLocator
    {
        /// <summary>
        /// Returns all the default file formats.
        /// </summary>
        public static IEnumerable<FileFormat> GetFormats()
        {
            return GetBuiltInFormats();
        }

        /// <summary>
        /// Returns all the concrete <see cref="FileFormat"/> types found in the specified assembly.
        /// </summary>
        /// <param name="assembly">The assembly which contains the file format definitions.</param>
#if NET5_0_OR_GREATER
        [RequiresUnreferencedCode("This method uses reflection to scan for FileFormat types. For AOT compatibility, consider using GetFormats() without parameters for built-in formats, or manually register your custom formats.")]
#endif
        public static IEnumerable<FileFormat> GetFormats(Assembly assembly)
        {
            if(assembly == null)
            {
                throw new ArgumentNullException(nameof(assembly));
            }

            // Check if this is our own assembly containing the built-in formats
            if (assembly == typeof(FileFormatLocator).Assembly)
            {
                return GetBuiltInFormats();
            }

            // For external assemblies, use reflection (with appropriate attributes for trimming analysis)
            return GetFormatsUsingReflection(assembly);
        }

        /// <summary>
        /// Returns all the concrete <see cref="FileFormat"/> types found in the specified assembly.
        /// </summary>
        /// <param name="assembly">The assembly which contains the file format definitions.</param>
        /// <param name="includeDefaults">Whether to include the default format definitions with the results from the external assembly.</param>
#if NET5_0_OR_GREATER
        [RequiresUnreferencedCode("This method uses reflection to scan for FileFormat types. For AOT compatibility, consider using GetFormats() without parameters for built-in formats, or manually register your custom formats.")]
#endif
        public static IEnumerable<FileFormat> GetFormats(Assembly assembly, bool includeDefaults)
        {
            var formatsInAssembly = GetFormats(assembly);

            if (!includeDefaults)
            {
                return formatsInAssembly;
            }
            else
            {
                var formatsThisAssembly = GetFormats();
                return formatsInAssembly.Union(formatsThisAssembly);
            }
        }

        /// <summary>
        /// Uses reflection to discover FileFormat types in an assembly.
        /// This method is marked with appropriate attributes for trimming analysis.
        /// </summary>
#if NET5_0_OR_GREATER
        [RequiresUnreferencedCode("This method uses reflection to scan for FileFormat types which may be trimmed.")]
#endif
        private static IEnumerable<FileFormat> GetFormatsUsingReflection(Assembly assembly)
        {
            return assembly.GetTypes()
                 .Where(t => typeof(FileFormat).IsAssignableFrom(t))
                 .Where(t => !t.GetTypeInfo().IsAbstract)
                 .Where(t => t.GetConstructors().Any(c => c.GetParameters().Length == 0))
                 .Select(t => Activator.CreateInstance(t))
                 .OfType<FileFormat>();
        }
    }
}
