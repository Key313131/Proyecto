using Proyecto.DynamicStructure;

namespace Proyecto.Algorithms
{
    public static class Busqueda
    {

        public static int Binaria<T>(T[] ordenado, Func<T, int> compararConBuscado, out int comparaciones)
        {
            comparaciones = 0;
            int inicio = 0;
            int fin = ordenado.Length - 1;

            while (inicio <= fin)
            {
                int medio = inicio + (fin - inicio) / 2;
                int resultado = compararConBuscado(ordenado[medio]);
                comparaciones++;

                if (resultado == 0)
                {
                    return medio;
                }
                if (resultado < 0)
                {
                    inicio = medio + 1;     
                }
                else
                {
                    fin = medio - 1;        
                }
            }
            return -1;
        }

        public static int PrimeroQueCumple<T>(T[] ordenado, Predicate<T> condicion )
        {
            int inicio = 0;
            int fin = ordenado.Length;     

            while (inicio < fin)
            {
                int medio = inicio + (fin - inicio) / 2;
                if (condicion(ordenado[medio]))
                {
                    fin = medio;            
                }
                else
                {
                    inicio = medio + 1;    
                }
            }
            return inicio;
        }

        public static T[] Filtrar<T>(T[] datos, int inicio, int fin, Predicate<T> condicion) where T : class
        {
            Lista<T> encontrados = new Lista<T>();
            for (int i = inicio; i < fin; i++)
            {
                if (condicion(datos[i]))
                {
                    encontrados.Add(datos[i]);
                }
            }
            return Arreglo(encontrados);
        }

        public static T[] Arreglo<T>(Lista<T> lista) where T : class
        {
            T[] arreglo = new T[lista.Count];
            int i = 0;
            foreach (T elemento in lista)
            {
                arreglo[i] = elemento;
                i++;
            }
            return arreglo;
        }
    }
}
